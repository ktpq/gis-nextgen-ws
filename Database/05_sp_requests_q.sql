SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- REQUESTS_Q : ดึงรายการคำร้องแบบแบ่งหน้า ใช้ได้ทั้ง 3 role
--
-- (เขียนทับ placeholder เดิมที่เป็นแค่ SELECT * FROM requests)
--
-- ขอบเขตข้อมูลตัดสินจาก @PI_ROLE ซึ่ง "ต้องมาจาก JWT เท่านั้น" ไม่ใช่จาก query string
--   User       -> เห็นเฉพาะคำร้องที่ตัวเองแจ้ง
--   Technician -> เห็นเฉพาะงานที่ตัวเองรับ
--   Admin      -> เห็นทั้งหมด
--   อื่น ๆ     -> ปฏิเสธ (fail closed) ค่าเริ่มต้นต้องเป็น "ไม่เห็นอะไรเลย" ไม่ใช่ "เห็นทั้งหมด"
--
-- @PI_STATUSES รับเป็น CSV ของ display status เช่น 'accepted,inProgress'
--   เพราะแท็บ "กำลังดำเนินการ" ของหน้าช่าง = accepted หรือ inProgress
CREATE OR ALTER PROC [dbo].[REQUESTS_Q]
    @PI_USER_ID        int,
    @PI_ROLE           varchar(20),
    @PI_STATUSES       varchar(200)  = NULL,
    @PI_PRIORITY       varchar(20)   = NULL,
    @PI_FROM           date          = NULL,
    @PI_TO             date          = NULL,
    @PI_PAGE           int           = 1,
    @PI_PAGE_SIZE      int           = 10,

    @PO_TOTAL_COUNT    int           OUTPUT,
    @PO_STATUS         int           OUTPUT,
    @PO_STATUS_MSG     nvarchar(max) OUTPUT,
    @PO_ERROR_DETAIL   nvarchar(max) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SET @PO_STATUS       = 1;
    SET @PO_TOTAL_COUNT  = 0;
    SET @PO_STATUS_MSG   = NULL;
    SET @PO_ERROR_DETAIL = NULL;

    BEGIN TRY
        ----------------------------------------------------------------
        -- validation
        ----------------------------------------------------------------
        IF ISNULL(@PI_USER_ID, 0) <= 0
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'ไม่พบข้อมูลผู้ใช้';
            SET @PO_ERROR_DETAIL = N'Validation: @PI_USER_ID is required';
            RETURN;
        END

        -- fail closed: role ที่ไม่รู้จักต้องถูกปฏิเสธตั้งแต่ตรงนี้
        IF ISNULL(@PI_ROLE, '') NOT IN ('User', 'Admin', 'Technician')
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'ไม่มีสิทธิ์เข้าถึงข้อมูลนี้';
            SET @PO_ERROR_DETAIL = CONCAT(N'Validation: unknown @PI_ROLE -> ', ISNULL(@PI_ROLE, N'NULL'));
            RETURN;
        END

        SET @PI_PRIORITY = NULLIF(LTRIM(RTRIM(ISNULL(@PI_PRIORITY, ''))), '');

        IF @PI_PRIORITY IS NOT NULL AND @PI_PRIORITY NOT IN ('Low', 'Medium', 'High', 'Critical')
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'ระดับความสำคัญไม่ถูกต้อง';
            SET @PO_ERROR_DETAIL = CONCAT(N'Validation: @PI_PRIORITY -> ', @PI_PRIORITY);
            RETURN;
        END

        SET @PI_STATUSES = NULLIF(LTRIM(RTRIM(ISNULL(@PI_STATUSES, ''))), '');

        IF @PI_STATUSES IS NOT NULL AND EXISTS (
            SELECT 1 FROM STRING_SPLIT(@PI_STATUSES, ',')
            WHERE LTRIM(RTRIM([value])) NOT IN
                  ('submitted', 'approved', 'accepted', 'inProgress', 'completed', 'cancelled')
        )
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'สถานะที่เลือกไม่ถูกต้อง';
            SET @PO_ERROR_DETAIL = CONCAT(N'Validation: @PI_STATUSES -> ', @PI_STATUSES);
            RETURN;
        END

        IF @PI_FROM IS NOT NULL AND @PI_TO IS NOT NULL AND @PI_FROM > @PI_TO
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'ช่วงวันที่ไม่ถูกต้อง';
            SET @PO_ERROR_DETAIL = N'Validation: @PI_FROM is later than @PI_TO';
            RETURN;
        END

        -- clamp: ถ้าไม่จำกัด ใครส่ง pageSize=999999 มาก็ดึงทั้งตารางได้
        SET @PI_PAGE      = CASE WHEN ISNULL(@PI_PAGE, 1) < 1 THEN 1 ELSE @PI_PAGE END;
        SET @PI_PAGE_SIZE = CASE WHEN ISNULL(@PI_PAGE_SIZE, 10) NOT BETWEEN 1 AND 100 THEN 10 ELSE @PI_PAGE_SIZE END;

        ----------------------------------------------------------------
        -- ดึงข้อมูล
        ----------------------------------------------------------------
        ;WITH base AS (
            SELECT
                r.id,
                r.user_id,
                r.technician_id,
                r.title,
                r.description,
                r.latitude,
                r.longitude,
                r.status,
                r.priority,
                r.created_at,
                r.completed_at,
                r.accepted_at,
                reporter.name AS reporter_name,
                tech.name     AS technician_name,

                -- approved_at = ครั้งแรกที่คำร้องถูกเปลี่ยนเป็น InProgress (แอดมินอนุมัติ)
                -- started_at  = ครั้งแรกที่ "ช่างที่ถืองานอยู่" บันทึก InProgress (ช่างกดเริ่มงาน)
                --               ใช้แยก accepted (รับแล้วยังไม่เริ่ม) ออกจาก inProgress
                ap.approved_at,
                st.started_at,

                img.object_key AS thumbnail_object_key,
                (
                    SELECT COUNT(*)
                    FROM dbo.request_images c
                    WHERE c.request_id = r.id AND c.stage = 'before'
                ) AS image_count
            FROM dbo.requests r
            LEFT JOIN dbo.users reporter ON reporter.id = r.user_id
            LEFT JOIN dbo.users tech     ON tech.id     = r.technician_id
            -- แยกเป็นสอง APPLY แทนที่จะรวมเป็นอันเดียวด้วย MIN(CASE WHEN ...)
            -- เพราะ SQL Server ห้ามอ้างคอลัมน์จากตารางข้างนอก (r.technician_id)
            -- ปนอยู่ใน expression ของ aggregate ร่วมกับคอลัมน์อื่น (error 8124)
            -- ย้ายเงื่อนไขมาไว้ใน WHERE แทนแล้วใช้ได้ปกติ และอ่านง่ายกว่าด้วย
            OUTER APPLY (
                SELECT MIN(h.changed_at) AS approved_at
                FROM dbo.status_history h
                WHERE h.request_id = r.id
                  AND h.status = 'InProgress'
            ) ap
            OUTER APPLY (
                SELECT MIN(h.changed_at) AS started_at
                FROM dbo.status_history h
                WHERE h.request_id = r.id
                  AND h.status = 'InProgress'
                  AND h.changed_by = r.technician_id
            ) st
            OUTER APPLY (
                SELECT TOP 1 i.object_key
                FROM dbo.request_images i
                WHERE i.request_id = r.id AND i.stage = 'before'
                ORDER BY i.image_id
            ) img
            WHERE
                (
                       (@PI_ROLE = 'Admin')
                    OR (@PI_ROLE = 'User'       AND r.user_id       = @PI_USER_ID)
                    OR (@PI_ROLE = 'Technician' AND r.technician_id = @PI_USER_ID)
                )
                AND (@PI_PRIORITY IS NULL OR r.priority = @PI_PRIORITY)
                AND (@PI_FROM     IS NULL OR CAST(r.created_at AS date) >= @PI_FROM)
                AND (@PI_TO       IS NULL OR CAST(r.created_at AS date) <= @PI_TO)
        ),
        enriched AS (
            SELECT
                b.*,
                CASE
                    WHEN b.status = 'Cancelled'     THEN 'cancelled'
                    WHEN b.status = 'Completed'     THEN 'completed'
                    WHEN b.status = 'Submitted'     THEN 'submitted'
                    WHEN b.technician_id IS NULL    THEN 'approved'
                    WHEN b.started_at IS NOT NULL   THEN 'inProgress'
                    ELSE 'accepted'
                END AS display_status
            FROM base b
        ),
        -- แยก CTE ชั้นนี้ออกมาเพราะ display_status ที่เพิ่งคำนวณใน enriched
        -- จะอ้างถึงใน SELECT เดียวกันไม่ได้ ต้องรอชั้นถัดไป
        filtered AS (
            SELECT e.*
            FROM enriched e
            WHERE @PI_STATUSES IS NULL
               OR e.display_status IN (
                    SELECT LTRIM(RTRIM([value])) FROM STRING_SPLIT(@PI_STATUSES, ',')
                  )
        )
        -- พักผลลัพธ์ที่กรองแล้วลงตารางชั่วคราวก่อน แล้วค่อยนับและตัดหน้า
        --
        -- ทำไมไม่ใช้ COUNT(*) OVER() ในคิวรีเดียวจบ:
        --   ค่านั้นจะติดมากับ "แถว" ถ้าหน้าที่ขอเลยท้ายไปแล้วจนไม่มีแถวเหลือ
        --   ยอดรวมก็หายไปด้วย กลายเป็น 0 ทั้งที่จริง ๆ มีข้อมูลอยู่
        --   ซึ่งเกิดได้ง่ายมาก เช่น ผู้ใช้อยู่หน้า 4 แล้วกดกรองจนผลลัพธ์เหลือหน้าเดียว
        --   หน้าจอจะขึ้นว่า "ไม่มีข้อมูล" ทั้งที่มี
        -- ส่งยอดรวมผ่าน output param แทน จะได้ค่าถูกต้องเสมอไม่ว่าหน้าที่ขอจะมีแถวหรือไม่
        SELECT *
        INTO #filtered
        FROM filtered
        OPTION (RECOMPILE);

        SET @PO_TOTAL_COUNT = @@ROWCOUNT;

        SELECT
            q.id                   AS Id,

            -- รหัสที่ผู้ใช้เห็น เช่น RR-69-0001 (ปี พ.ศ. 2 หลัก + id 4 หลัก)
            -- ใช้ปีจาก created_at ซึ่งเก็บเป็น UTC จึงอาจต่างจากปีไทย 1 ปี
            -- เฉพาะคำร้องที่แจ้งช่วงเที่ยงคืนถึงตี 7 ของวันที่ 1 มกราคม
            CONCAT(
                'RR-',
                RIGHT(CONVERT(varchar(4), YEAR(q.created_at) + 543), 2),
                '-',
                RIGHT(CONCAT('0000', CONVERT(varchar(10), q.id)), 4)
            )                      AS Code,

            q.user_id              AS UserId,
            q.reporter_name        AS ReporterName,
            q.technician_id        AS TechnicianId,
            q.technician_name      AS TechnicianName,
            q.title                AS Title,
            q.description          AS Description,
            q.latitude             AS Latitude,
            q.longitude            AS Longitude,
            q.status               AS Status,
            q.display_status       AS DisplayStatus,
            q.priority             AS Priority,
            q.created_at           AS CreatedAt,
            q.completed_at         AS CompletedAt,
            q.accepted_at          AS AcceptedAt,
            q.approved_at          AS ApprovedAt,
            q.started_at           AS StartedAt,
            q.thumbnail_object_key AS ThumbnailObjectKey,
            q.image_count          AS ImageCount
        FROM #filtered q
        -- เรียงใหม่สุดขึ้นก่อนเสมอ ตรงกับที่ทั้ง 3 หน้าจอต้องการ
        --
        -- q.id DESC เป็นตัวตัดสินสุดท้าย ห้ามตัดออก
        -- ถ้าไม่มี แถวที่ created_at ตรงกันพอดีอาจสลับลำดับระหว่างการเรียกแต่ละครั้ง
        -- ทำให้แถวเดียวกันโผล่สองหน้า หรือหายไปเลยไม่โผล่หน้าไหน
        ORDER BY q.created_at DESC, q.id DESC
        OFFSET      (@PI_PAGE - 1) * @PI_PAGE_SIZE ROWS
        FETCH NEXT  @PI_PAGE_SIZE                  ROWS ONLY
        -- SP นี้มีหลายเส้นทาง (3 role x 12 แบบการเรียง x filter หลายชุด)
        -- แผนที่ SQL Server cache ไว้จากการรันครั้งแรกอาจไม่เหมาะกับครั้งถัดไป
        OPTION (RECOMPILE);
    END TRY
    BEGIN CATCH
        SET @PO_STATUS       = 0;
        SET @PO_STATUS_MSG   = N'ไม่สามารถดึงรายการคำร้องได้';
        SET @PO_ERROR_DETAIL = CONCAT('Error ', ERROR_NUMBER(), ' at line ', ERROR_LINE(), ': ', ERROR_MESSAGE());
    END CATCH
END
GO
