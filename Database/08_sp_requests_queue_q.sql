SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- REQUESTS_QUEUE_Q : คิวงานที่รอช่างรับ
--
-- "งานในคิว" = แอดมินอนุมัติแล้ว (status = 'InProgress') แต่ยังไม่มีช่างคนไหนกดรับ
-- ซึ่งตรงกับ displayStatus = 'approved'
--
-- เฉพาะช่างเท่านั้นที่เรียกได้ (ตรวจซ้ำอีกชั้นนอกจาก [Authorize(Roles)] ที่ controller)
--
-- หมายเหตุเรื่องโค้ดซ้ำ:
--   สูตร display_status / code และ join ชุดนี้ มีอยู่ 3 ที่
--   REQUESTS_Q, REQUESTS_DETAIL_Q และไฟล์นี้
--   ยอมให้ซ้ำเพื่อให้แต่ละ SP อ่านจบในตัวเอง ถ้าวันหลังแก้สูตรต้องไล่แก้ครบทั้งสาม
CREATE OR ALTER PROC [dbo].[REQUESTS_QUEUE_Q]
    @PI_USER_ID        int,
    @PI_ROLE           varchar(20),
    @PI_PAGE           int           = 1,
    @PI_PAGE_SIZE      int           = 20,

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

        -- fail closed: คิวงานเป็นของช่างเท่านั้น role อื่นถูกปฏิเสธ
        IF ISNULL(@PI_ROLE, '') <> 'Technician'
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'ไม่มีสิทธิ์เข้าถึงข้อมูลนี้';
            SET @PO_ERROR_DETAIL = CONCAT(N'Validation: queue requires Technician but got ', ISNULL(@PI_ROLE, N'NULL'));
            RETURN;
        END

        -- clamp: ถ้าไม่จำกัด ใครส่ง pageSize=999999 มาก็ดึงทั้งตารางได้
        SET @PI_PAGE      = CASE WHEN ISNULL(@PI_PAGE, 1) < 1 THEN 1 ELSE @PI_PAGE END;
        SET @PI_PAGE_SIZE = CASE WHEN ISNULL(@PI_PAGE_SIZE, 20) NOT BETWEEN 1 AND 100 THEN 20 ELSE @PI_PAGE_SIZE END;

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
                -- ใช้เรียงคิว งานที่เพิ่งอนุมัติจะอยู่บนสุดในกลุ่มความสำคัญเดียวกัน
                ap.approved_at,

                -- งานในคิวยังไม่มีช่าง started_at จึงเป็น NULL เสมอ
                -- ดึงมาด้วยเพื่อให้ชุดคอลัมน์ตรงกับ REQUESTS_Q
                st.started_at,

                img.object_key AS thumbnail_object_key,
                (
                    SELECT COUNT(*)
                    FROM dbo.request_images c
                    WHERE c.request_id = r.id AND c.stage = 'before'
                ) AS image_count,

                -- จัดอันดับความสำคัญเป็นตัวเลขเพื่อเรียง Critical -> Low
                -- (คอลัมน์นี้เคยมีใน REQUESTS_Q แต่ถูกลบตอนตัดฟีเจอร์ sort ออก)
                CASE r.priority
                    WHEN 'Critical' THEN 4
                    WHEN 'High'     THEN 3
                    WHEN 'Medium'   THEN 2
                    WHEN 'Low'      THEN 1
                    ELSE 0
                END AS priority_rank
            FROM dbo.requests r
            LEFT JOIN dbo.users reporter ON reporter.id = r.user_id
            LEFT JOIN dbo.users tech     ON tech.id     = r.technician_id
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
            WHERE r.status = 'InProgress'
              AND r.technician_id IS NULL
        )
        -- พักผลลัพธ์ลงตารางชั่วคราวก่อน เพื่อให้นับยอดรวมได้แม้หน้าที่ขอจะเลยท้ายไปแล้ว
        -- (ถ้าใช้ COUNT(*) OVER() ยอดรวมจะติดมากับแถว พอไม่มีแถวก็ได้ 0 ทั้งที่มีข้อมูล)
        SELECT *
        INTO #queue
        FROM base;

        SET @PO_TOTAL_COUNT = @@ROWCOUNT;

        SELECT
            q.id                   AS Id,

            -- สูตรเดียวกับ REQUESTS_Q ถ้าแก้ต้องแก้ทุกที่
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

            -- งานในคิวเข้าเงื่อนไข technician_id IS NULL เสมอ ค่านี้จึงเป็น 'approved' ทุกแถว
            -- เขียน CASE เต็มไว้เพื่อให้ชุดคอลัมน์และความหมายตรงกับ SP ตัวอื่น
            CASE
                WHEN q.status = 'Cancelled'      THEN 'cancelled'
                WHEN q.status = 'Completed'      THEN 'completed'
                WHEN q.status = 'Submitted'      THEN 'submitted'
                WHEN q.technician_id IS NULL     THEN 'approved'
                WHEN q.started_at IS NOT NULL    THEN 'inProgress'
                ELSE 'accepted'
            END                    AS DisplayStatus,

            q.priority             AS Priority,
            q.created_at           AS CreatedAt,
            q.completed_at         AS CompletedAt,
            q.accepted_at          AS AcceptedAt,
            q.approved_at          AS ApprovedAt,
            q.started_at           AS StartedAt,
            q.thumbnail_object_key AS ThumbnailObjectKey,
            q.image_count          AS ImageCount
        FROM #queue q
        -- เรียงตามที่หน้า job-queue ต้องการ: งานวิกฤตขึ้นก่อน แล้วงานที่เพิ่งอนุมัติขึ้นก่อน
        -- q.id DESC เป็นตัวตัดสินสุดท้าย ห้ามตัดออก
        -- ถ้าไม่มี แถวที่ความสำคัญกับเวลาอนุมัติเท่ากันอาจสลับลำดับระหว่างการเรียกแต่ละครั้ง
        -- ทำให้แถวเดียวกันโผล่สองหน้า หรือหายไปเลยไม่โผล่หน้าไหน
        ORDER BY q.priority_rank DESC, q.approved_at DESC, q.id DESC
        OFFSET      (@PI_PAGE - 1) * @PI_PAGE_SIZE ROWS
        FETCH NEXT  @PI_PAGE_SIZE                  ROWS ONLY;
    END TRY
    BEGIN CATCH
        SET @PO_STATUS       = 0;
        SET @PO_STATUS_MSG   = N'ไม่สามารถดึงคิวงานได้';
        SET @PO_ERROR_DETAIL = CONCAT('Error ', ERROR_NUMBER(), ' at line ', ERROR_LINE(), ': ', ERROR_MESSAGE());
    END CATCH
END
GO
