SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- REQUESTS_DETAIL_Q : ดึงคำร้องหนึ่งรายการ พร้อมรูปทุกใบและประวัติการเปลี่ยนสถานะ
--
-- คืน 3 result set เรียงกัน (ฝั่ง C# อ่านด้วย Dapper QueryMultipleAsync):
--   1. ตัวคำร้อง              0 หรือ 1 แถว
--   2. รูปทุกใบ               เรียง stage แล้วตาม image_id
--   3. ประวัติสถานะ            เรียง changed_at เก่า -> ใหม่ พร้อมชื่อและบทบาทคนที่เปลี่ยน
--
-- ทำไมไม่ยัดเป็น result set เดียว: ถ้า join รูปกับประวัติเข้าด้วยกัน แถวจะคูณกัน
-- (รูป 3 ใบ x ประวัติ 4 รายการ = 12 แถวซ้ำ ๆ) ต้องมานั่งแยกซ้ำฝั่ง C# อีก
--
-- @PI_ROLE ต้องมาจาก JWT เท่านั้น ห้ามรับจาก query string
CREATE OR ALTER PROC [dbo].[REQUESTS_DETAIL_Q]
    @PI_REQUEST_ID     int,
    @PI_USER_ID        int,
    @PI_ROLE           varchar(20),

    @PO_STATUS         int           OUTPUT,
    @PO_STATUS_MSG     nvarchar(max) OUTPUT,
    @PO_ERROR_DETAIL   nvarchar(max) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SET @PO_STATUS       = 1;
    SET @PO_STATUS_MSG   = NULL;
    SET @PO_ERROR_DETAIL = NULL;

    BEGIN TRY
        ----------------------------------------------------------------
        -- validation
        ----------------------------------------------------------------
        ----------------------------------------------------------------
        -- ข้อมูลไม่ถูกต้อง = ไม่มีสิทธิ์ ไม่ใช่ error
        --
        -- จงใจ "ไม่" RETURN ตรงนี้ เพราะ SP นี้สัญญาว่าจะคืน 3 result set เสมอ
        -- ถ้า RETURN ก่อนจะได้ 0 result set แล้วฝั่ง C# ที่ใช้ QueryMultipleAsync
        -- จะพังตอนอ่าน grid ที่สอง ("No columns were selected")
        -- ปล่อยให้ @ALLOWED = 0 แล้วไหลลงไปคืน 3 ชุดว่าง ๆ ตามปกติแทน
        -- ผลที่ client เห็นคือ 404 เหมือนกรณีไม่มีสิทธิ์อื่น ๆ ซึ่งถูกต้องแล้ว
        --
        -- @PO_ERROR_DETAIL เก็บสาเหตุไว้ให้ log เท่านั้น ไม่ถูกส่งออก API
        ----------------------------------------------------------------
        DECLARE @ALLOWED bit = 0;

        IF ISNULL(@PI_USER_ID, 0) <= 0
            SET @PO_ERROR_DETAIL = N'Validation: @PI_USER_ID is required';
        ELSE IF ISNULL(@PI_ROLE, '') NOT IN ('User', 'Admin', 'Technician')
            SET @PO_ERROR_DETAIL = CONCAT(N'Validation: unknown @PI_ROLE -> ', ISNULL(@PI_ROLE, N'NULL'));
        ELSE
        ----------------------------------------------------------------
        -- เช็คสิทธิ์ครั้งเดียว แล้วใช้ค่านี้คุมทั้ง 3 result set
        --
        -- สำคัญ: ต้องเช็คที่ query ไม่ใช่แค่ที่ route
        -- [Authorize(Roles = "User")] กันช่างไม่ให้ยิง endpoint ของประชาชนได้
        -- แต่ไม่ได้กันประชาชน ก. ไม่ให้เปิดคำร้องของประชาชน ข. เพราะ role เดียวกัน
        -- (ช่องโหว่ IDOR — แค่เปลี่ยนเลขใน URL ก็ไล่อ่านของคนอื่นได้หมด)
        ----------------------------------------------------------------
        IF EXISTS (
            SELECT 1
            FROM dbo.requests r
            WHERE r.id = @PI_REQUEST_ID
              AND (
                     (@PI_ROLE = 'Admin')
                  OR (@PI_ROLE = 'User'       AND r.user_id = @PI_USER_ID)
                  OR (@PI_ROLE = 'Technician' AND (
                           r.technician_id = @PI_USER_ID
                           -- งานในคิว: อนุมัติแล้วแต่ยังไม่มีช่างรับ
                           -- ช่างต้องเปิดดูรูปและตำแหน่งก่อนตัดสินใจกดรับงาน
                        OR (r.technician_id IS NULL AND r.status = 'InProgress')
                     ))
              )
        )
            SET @ALLOWED = 1;

        ----------------------------------------------------------------
        -- result set 1: ตัวคำร้อง
        ----------------------------------------------------------------
        SELECT
            r.id                   AS Id,

            -- รหัสที่ผู้ใช้เห็น เช่น RR-69-0001 (ปี พ.ศ. 2 หลัก + id 4 หลัก)
            -- สูตรเดียวกับใน REQUESTS_Q ถ้าแก้ต้องแก้ทั้งสองที่
            CONCAT(
                'RR-',
                RIGHT(CONVERT(varchar(4), YEAR(r.created_at) + 543), 2),
                '-',
                RIGHT(CONCAT('0000', CONVERT(varchar(10), r.id)), 4)
            )                      AS Code,

            r.user_id              AS UserId,
            reporter.name          AS ReporterName,

            -- เบอร์โทรผู้แจ้งคืนเฉพาะแอดมิน เพราะมีแค่หน้า admin ที่ใช้
            -- ถ้าคืนให้ทุก role ช่างเปิด DevTools ดู response ก็เห็นเบอร์ได้
            -- ทั้งที่หน้าจอไม่ได้ตั้งใจให้เห็น (ซ่อนที่ UI ไม่ใช่การซ่อนจริง)
            CASE WHEN @PI_ROLE = 'Admin' THEN reporter.phone END AS ReporterPhone,

            r.technician_id        AS TechnicianId,
            tech.name              AS TechnicianName,

            r.title                AS Title,
            r.description          AS Description,
            r.latitude             AS Latitude,
            r.longitude            AS Longitude,
            r.status               AS Status,

            CASE
                WHEN r.status = 'Cancelled'      THEN 'cancelled'
                WHEN r.status = 'Completed'      THEN 'completed'
                WHEN r.status = 'Submitted'      THEN 'submitted'
                WHEN r.technician_id IS NULL     THEN 'approved'
                WHEN st.started_at IS NOT NULL   THEN 'inProgress'
                ELSE 'accepted'
            END                    AS DisplayStatus,

            r.priority             AS Priority,
            r.created_at           AS CreatedAt,
            r.completed_at         AS CompletedAt,
            r.accepted_at          AS AcceptedAt,
            ap.approved_at         AS ApprovedAt,
            st.started_at          AS StartedAt
        FROM dbo.requests r
        LEFT JOIN dbo.users reporter ON reporter.id = r.user_id
        LEFT JOIN dbo.users tech     ON tech.id     = r.technician_id

        -- approved_at = ครั้งแรกที่คำร้องถูกเปลี่ยนเป็น InProgress (แอดมินอนุมัติ)
        OUTER APPLY (
            SELECT MIN(h.changed_at) AS approved_at
            FROM dbo.status_history h
            WHERE h.request_id = r.id
              AND h.status = 'InProgress'
        ) ap

        -- started_at = ครั้งแรกที่ "ช่างที่ถืองานอยู่" บันทึก InProgress (ช่างกดเริ่มงาน)
        -- ใช้แยก accepted (รับแล้วยังไม่เริ่ม) ออกจาก inProgress
        OUTER APPLY (
            SELECT MIN(h.changed_at) AS started_at
            FROM dbo.status_history h
            WHERE h.request_id = r.id
              AND h.status = 'InProgress'
              AND h.changed_by = r.technician_id
        ) st
        WHERE @ALLOWED = 1
          AND r.id = @PI_REQUEST_ID;

        ----------------------------------------------------------------
        -- result set 2: รูปทุกใบ
        -- คืนทั้ง before และ after ให้ frontend แยกเอง (หน้าช่างใช้ทั้งสอง stage)
        ----------------------------------------------------------------
        SELECT
            i.image_id     AS ImageId,
            i.object_key   AS ObjectKey,
            i.stage        AS Stage,
            i.uploaded_at  AS UploadedAt
        FROM dbo.request_images i
        WHERE @ALLOWED = 1
          AND i.request_id = @PI_REQUEST_ID
        -- เรียง before มาก่อน after ตามลำดับเวลาจริงของงาน
        -- (เรียงตามตัวอักษรเฉย ๆ จะได้ after ขึ้นก่อนเพราะ a มาก่อน b)
        ORDER BY CASE i.stage WHEN 'before' THEN 0 ELSE 1 END, i.image_id;

        ----------------------------------------------------------------
        -- result set 3: ประวัติสถานะ
        -- join users เพื่อเอาชื่อและบทบาทคนที่เปลี่ยน เพราะไทม์ไลน์พิมพ์ว่า
        -- "สมศรี รักถิ่น · ผู้แจ้ง" ใต้แต่ละขั้น
        ----------------------------------------------------------------
        SELECT
            h.history_id   AS HistoryId,
            h.status       AS Status,
            h.changed_by   AS ChangedBy,
            u.name         AS ChangedByName,
            u.role         AS ChangedByRole,
            h.changed_at   AS ChangedAt,
            h.comment      AS Comment
        FROM dbo.status_history h
        LEFT JOIN dbo.users u ON u.id = h.changed_by
        WHERE @ALLOWED = 1
          AND h.request_id = @PI_REQUEST_ID
        ORDER BY h.changed_at, h.history_id;
    END TRY
    BEGIN CATCH
        SET @PO_STATUS       = 0;
        SET @PO_STATUS_MSG   = N'ไม่สามารถดึงรายละเอียดคำร้องได้';
        SET @PO_ERROR_DETAIL = CONCAT('Error ', ERROR_NUMBER(), ' at line ', ERROR_LINE(), ': ', ERROR_MESSAGE());
    END CATCH
END
GO
