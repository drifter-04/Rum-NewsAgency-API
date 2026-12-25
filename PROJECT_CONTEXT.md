# Project: News Agency Backend API (3-Tier)

## 1. Technical Stack, Architecture & Mentorship Rules
- **Architecture:** Strict 3-tier architecture (`Rum.API` -> `Rum.BLL` -> `Rum.DAL`).
- **Framework:** ASP.NET Core Web API, .NET / C#.
- **Data Access:** Raw ADO.NET (`SqlConnection`, `SqlCommand`, `SqlDataReader`, `SqlTransaction`).
- **Database:** Microsoft SQL Server (`NewsAgencyDb`).
- **Configuration:** Externalized connection string (`DefaultConnection`) via `appsettings.json`, injected via ASP.NET Core DI.
- **Layer & Folder Conventions:**
  - `Rum.DAL`: `Data/`, `Entities/` (raw DB row models & joined read-models, query filters), `Repositories/` (ADO.NET implementations + interfaces).
  - `Rum.BLL`: `Common/` (`Exceptions.cs`, `ArticleStatuses.cs`), `Models/` (domain models & `PagedResult<T>`), `Services/` (business rules, state machine, DAL-to-BLL mapping).
  - `Rum.API`: `DTOs/{Feature}/` (request/response separation), `Controllers/`.
- **Standards:**
  - Custom exceptions (`ValidationException`, `NotFoundException`, `ConflictException`) in `Rum.BLL/Common`.
  - CamelCase parameter and route token casing (`{id:int}`, `int id`) across all endpoints.
  - Standard REST status codes: `200 OK` (reads/lists), `201 Created` with `Location` header, `204 NoContent` (updates/deletions), `400 BadRequest`, `404 NotFound`, `409 Conflict`.
- **Mentorship & Collaboration Preferences (User Directives):**
  - **No-code-by-default:** Guide through architectural design, trade-offs, edge cases, and checklists rather than writing C# implementation code unless explicitly requested.
  - **SQL Scripts:** Only provide `INSERT`/seed SQL scripts when explicitly requested for testing; verify actual schema via SSMS first.
  - **Honest Best-Practice Feedback:** Explicitly flag shortcuts or technical debt so the user knows what is "good enough for now" vs. production best practice.

## 2. Database Schema (Created, Seeded & Verified in SSMS)
- **Roles:** RBAC (`RoleId`, `RoleName` — seeded: `Admin`, `Journalist`, `Editor`).
- **Users:** User accounts (`UserId`, `FullName`, `Email`, `PasswordHash`, `CreatedAt` — seeded: `UserId` 1, 2, 3).
- **UserRoles:** Many-to-Many junction table (`UserId`, `RoleId`).
- **Categories:** `CategoryId`, `Name` (Unique), `IsDeleted` (Soft Delete; seeded active `1–4` and soft-deleted `5–6`).
- **Tags:** `TagId`, `Name` (Unique; seeded `1–4`).
- **Articles:** Core content entity (`ArticleId`, `Title`, `Summary` [`NOT NULL`], `Body`, `Status`, `AuthorId`, `CategoryId`, `CreatedAt`, `UpdatedAt`, `ScheduledPublishAt`, `PublishedAt`, `IsDeleted`). *(Note: `ScheduledPublishAt` column exists in DB as nullable, though the background worker feature is deferred).*
- **Media:** 1-to-Many relation to Articles (`MediaId`, `ArticleId`, `FilePath`, `AltText`, `IsCover`, `DisplayOrder`, `UploadedAt`).
- **ArticleTags:** Many-to-Many junction (`ArticleId`, `TagId`).
- **ArticleMetrics:** 1-to-1 write-isolation table (`ArticleId`, `ViewCount`, `LastViewedAt`).
- **ArticleAuditLogs:** Append-only status transition log (`LogId`, `ArticleId`, `ActionUserId`, `OldStatus`, `NewStatus`, `EditorialNote`, `ChangedAt`).

## 3. Project Status & Progress (~72% Complete)
- **Phase 1 (Database Design & Scripting):** COMPLETED.
- **Phase 2 (Solution & 3-Tier Setup):** COMPLETED.
  - Projects: `Rum.API`, `Rum.BLL`, `Rum.DAL`.
  - Project references established; `Microsoft.Data.SqlClient` configured; `Rum.API` designated as Startup Project.
- **Phase 3 (Core CRUD - Category Module):** COMPLETED & VERIFIED (`GET`, `GET/{id}`, `POST`, `PUT`, `DELETE` soft-delete).
- **Phase 4 (Core CRUD - Tag Module):** COMPLETED & VERIFIED across DAL, BLL, and API.
- **Phase 5 (Core Article Module - CRUD, Workflow, Metrics & Audit):** CORE COMPLETED + PUBLIC/EDITORIAL SPLIT IMPLEMENTED (pending final Swagger check on list split).
  - **DAL (`ArticleFilter` & `ArticleRepository`):**
    - Extended `ArticleFilter` with optional `DateTime? PublishedBeforeUtc`.
    - Updated `GetAllAsync` to use a single dynamic `whereBuilder` shared between `COUNT(1)` and `OFFSET/FETCH`; when `PublishedBeforeUtc` has a value, appends `a.PublishedAt IS NOT NULL AND a.PublishedAt <= @PublishedBeforeUtc` (`SqlDbType.DateTime2`) and switches ordering to `ORDER BY a.PublishedAt DESC, a.ArticleId DESC` (otherwise keeps `ORDER BY a.CreatedAt DESC, a.ArticleId DESC`).
    - Multi-resultset `GetByIdAsync` (`Articles` + `ArticleTags` + `ArticleAuditLogs`), transactional `CreateAsync` & `UpdateContentAsync` & `UpdateStatusAsync`, write-isolated `IncrementViewCountAsync`, and `SoftDeleteAsync`.
  - **BLL (`ArticleServices`):**
    - Input validation, editorial state-machine transitions (`Draft` -> `PendingReview` -> `Published`/`Rejected` -> `Archived`), edit lock during `PendingReview`/`Published`, mandatory `EditorialNote` on `Rejected`, automatic `PublishedAt` timestamping.
    - **`GetAllPublicAsync`**: Validates `PageNumber`/`PageSize`, constructs a clean `publicFilter` forcing `AuthorId = null`, `Status = ArticleStatuses.Published`, and `PublishedBeforeUtc = DateTime.UtcNow`, then calls `_articleRepo.GetAllAsync(publicFilter)` so SQL handles pagination & `TotalCount` accurately.
    - **`GetPublicByIdAsync`**: Validates `id > 0`, checks existence, enforces `Status == ArticleStatuses.Published` and `PublishedAt <= DateTime.UtcNow`, throws `NotFoundException` (`404`) otherwise.
  - **API (`ArticlesController` & DTOs):**
    - `GET /api/Articles/editorial`: Paginated & filtered list (`ArticleSummaryResponseDto`) for all statuses (`200 OK`, `400`).
    - `GET /api/Articles/Public`: Public paginated list (`PublicArticleSummaryResponseDto`) (`200 OK`, `400`). *(Minor pending: add `AuthorName = model.AuthorName` in `MapToPublicSummaryDto`, lowercase route to `"public"`).*
    - `GET /api/Articles/{id:int}/editorial`: Full article (`ArticleDetailResponseDto`) with tags & audit history (`200 OK`, `400`, `404`).
    - `GET /api/Articles/{id:int}/public`: Public article (`PublicArticleDetailResponseDto` inheriting from `PublicArticleSummaryResponseDto`, no `AuditLogs`) (`200 OK`, `400`, `404`). Verified in Swagger against seeded published (past), rejected/draft, and future-dated (`2026-12-31`) articles.
    - `POST /api/Articles`, `PUT /api/Articles/{id}`, `PATCH /api/Articles/{id}/status`, `POST /api/Articles/{id}/views`, `DELETE /api/Articles/{id}`.

## 4. Architectural Decisions, Problems Faced & Lessons Learned
1. **Category Soft-Delete Deprecation (Intentional Deviation from SRS `SR-AD-03`):**
  - *Decision:* Both `Categories` and `Articles` use `IsDeleted = 1` soft deletes without blocking soft-delete on categories that have historical articles.
  - *Rationale:* Preserves historical `CategoryName` via unfiltered `LEFT JOIN` while hiding deprecated categories from active dropdowns (`WHERE c.IsDeleted = 0`).
2. **DAL Read-Model Entities vs. API Response DTOs:**
  - *Decision:* `Rum.DAL.Entities.Article` includes joined fields (`AuthorName`, `CategoryName`, `ViewCount`, `CoverImageUrl`, `Tags`, `AuditLogs`) to prevent N+1 queries. `Rum.API` maps these to separate DTOs (`ArticleDetailResponseDto` vs. `PublicArticleDetailResponseDto`).
  - *BLL Model Reuse:* Kept a single `ArticleModel` in BLL and enforced public visibility in `GetPublicByIdAsync` and `GetAllPublicAsync`.
3. **Single `GetAllAsync` in DAL vs. Separate `GetPublicPagedAsync`:**
  - *Decision:* Kept one `GetAllAsync(ArticleFilter)` in `ArticleRepository` (DRY, avoids duplicating ADO.NET `COUNT(1)`/`OFFSET/FETCH` boilerplate). Public vs. editorial separation is enforced strictly in BLL (`GetAllPublicAsync`) and API (separate routes & DTOs).
4. **Compile Error (`CS0246`): `'ArticleStatus' could not be found` in `ArticleStatusUpdateModel`:**
  - *Fix:* Changed `TargetStatus` type to `string` (`ArticleStatuses` constants) and made `EditorialNote` nullable (`string?`).
5. **SQL Server Error `207`: `Invalid column name 'AuditLogId'` in `ArticleRepository.GetByIdAsync`:**
  - *Fix:* Aliased `al.LogId AS AuditLogId` in the third `SELECT` resultset.
6. **SSMS Schema Inspection Errors (`Msg 207`):**
  - *Problem:* Assumed `Roles.Name` (actual column is `RoleName`) and `sys.default_constraints.parent_object_id` (wrong column name).
  - *Fix:* Queried with `SELECT TOP 10 *` and `OBJECT_DEFINITION(c.default_object_id)`.
7. **Public `GetById` Implementation & Testing Pitfalls:**
  - *Copy-paste DTO/Swagger bugs:* Initially left `AuditLogs` on `PublicArticleDetailResponseDto` and `typeof(ArticleDetailResponseDto)` in `[ProducesResponseType]`.
  - *Wrong Service Method Called:* `GetPublicById` initially called `_articleService.GetByIdAsync(id)` instead of `GetPublicByIdAsync(id)`, leaking rejected and future articles until fixed.
  - *Future-Dated Article Check:* Article #5 (`Status = 'Published'`, `PublishedAt = 2026-12-31`) returned `404` on `/public`, confirming `PublishedAt <= DateTime.UtcNow`.
8. **Public List (`GetAllPublicAsync`) Implementation Pitfalls:**
  - *Tag DTO Type Mismatch:* `PublicArticleDetailResponseDto.Tags` used `List<PublicArticleTagResponseDto>` while `MapToPublicDetailDto` projected `ArticleTagResponseDto`. *Fix:* Aligned both types (cleanup of redundant `PublicArticleTagResponseDto` parked for later).
  - *Wrong LINQ & Layer for Filtering:* Initially ran `entities.Select(e => e.PublishedAt <= DateTime.UtcNow && e.Status == ArticleStatuses.Published);` *after* `_articleRepo.GetAllAsync(filter)` (wrong LINQ method, discarded return value, and breaks `OFFSET/FETCH` pagination & `TotalCount`). *Fix:* Move filtering into SQL `WHERE` via `ArticleFilter.PublishedBeforeUtc`.
  - *Passing Original `filter` & Over-Validating Caller Input:* Initially checked `if (filter.PublishedBeforeUtc is null) throw ValidationException(...)` (breaks all public calls since Controller doesn't send it) and accidentally passed `filter` instead of `publicFilter` to `_articleRepo.GetAllAsync(...)`. *Fix:* Removed the null check and passed `publicFilter`.
  - *Missing `SqlParameter` Size Handling:* Ensured `DateTime2` parameter copies in `ArticleRepository.GetAllAsync` only pass `param.Size` when `param.Size > 0`.
  - *Missing `AuthorName` in `MapToPublicSummaryDto`:* Noted to add `AuthorName = model.AuthorName` so public list cards don't return empty author names.

## 5. Best-Practice Gaps & Known Technical Debt (100% Hardening Backlog)
1. **API Query Contract Separation (`PublicArticleQueryParameters`):** `GetpublicAll` currently accepts editorial `ArticleQueryParameters`, exposing `Status` and `AuthorId` in Swagger even though BLL overrides them. *Fix:* Create `PublicArticleQueryParameters` (`PageNumber`, `PageSize`, `CategoryId`, `TagId`, `SearchTerm`) and standardize route casing to `[HttpGet("public")]`.
2. **Editorial Route Protection (JWT + RBAC + Ownership):** Filtering alone does not block calls to `GET /api/Articles/editorial`, `GET /api/Articles/{id}/editorial`, or `PATCH /status`. *Fix:* Protect editorial endpoints with `[Authorize(Roles = "Editor,Admin")]` (or explicit policies), source `AuthorId` / `ActionUserId` from JWT claims, and enforce author-ownership checks for `Journalist` edits.
3. **DAL Defense-in-Depth (`ArticleRepository.GetAllAsync`):** Accepting a generic `ArticleFilter` means a direct call outside `GetAllPublicAsync` can forget `PublishedBeforeUtc`. *Fix:* Keep `ArticleRepository` `internal` so all reads are forced through BLL, or add an explicit `OnlyPublished` / `PublishedBeforeUtc` query contract and document in `IArticleRepository` that public reads must use `GetAllPublicAsync`.
4. **SQL & BLL Accuracy / Performance Hardening:**
   - **Time Consistency (`Clock Skew`):** Replace scattered `DateTime.UtcNow` usage with `TimeProvider` (or `IClock`) for testability and verify `PublishedAt` values in SQL Server are stored in UTC.
   - **Composite Index:** Add an index on `(Status, IsDeleted, PublishedAt DESC)` with `INCLUDE (Title, Summary, CategoryId, AuthorId)` to reduce row scans in `COUNT(1)` and `OFFSET/FETCH`.
   - **DTO Cleanup:** Add `AuthorName = model.AuthorName` in `MapToPublicSummaryDto` and remove redundant `PublicArticleTagResponseDto` if unused.
   - **Unified Exception Handling:** Enable `GlobalExceptionHandler` (`IExceptionHandler`) to map `ValidationException`, `NotFoundException`, and `ConflictException` to `ProblemDetails` without leaking internal details.
5. **Mixed Public & Editorial Routes in One Controller (Note for Auth/RBAC Phase):** Separating `ArticlesController` (public) and `EditorialArticlesController` (class-level `[Authorize]`) is cleaner once RBAC is added.
6. **Read-Path Over-Fetching (Deferred):** `GetPublicByIdAsync` calls `_articleRepo.GetByIdAsync(id)`, fetching `AuditLogs` from SQL only for the API mapper to discard them.

## 6. Remaining Missing Features & Current Priorities
### Active Module Roadmap (Focus Now)
1. **Finish Article List Split Verification (`SR-PU-01`, `SR-PU-02`):**
  - Add `AuthorName = model.AuthorName` to `MapToPublicSummaryDto` and lowercase `[HttpGet("public")]`.
  - Verify `GET /api/Articles/public` (no drafts/rejected/future articles, accurate `TotalCount`) and `GET /api/Articles/editorial` (all statuses visible) in Swagger.
2. **Option A — Media Sub-Module (`Media` table):**
  - Build `MediaRepository`, `MediaServices`, and endpoints (`GET /api/Articles/{articleId}/media`, `POST /api/Articles/{articleId}/media`, `DELETE /api/Media/{id}`, `PATCH /api/Media/{id}/cover`).
3. **Option B — Users, Roles & JWT Authentication (`Users`, `Roles`, `UserRoles` tables):**
  - Build `UserRepository`, `AuthServices`, and `AuthController` (`POST /api/Auth/login`) to issue JWTs with `UserId` and `Role` claims (`Admin`, `Journalist`, `Editor`).
  - Replace manual `AuthorId` / `ActionUserId` fields with `HttpContext.User` claims and enforce `[Authorize(Roles = "...")]` + author-ownership checks (`SR-AR-01`, `SR-AR-05`, `SR-AR-09`, `SR-AD-01`).
4. **Emergency Takedown (`SR-AR-15`):**
  - Add `Suspended` status (`Published <-> Suspended` / `Suspended -> Archived`) to `ArticleStatuses` and `ArticleServices`.

### Parked / Deferred Backlog (Revisit Later)
- **Scheduled Publishing & Background Worker (`SR-AR-12`, `SR-AR-13`, `SR-AR-14`):** `Scheduled` status and 60-second `BackgroundService` (`PeriodicTimer` + `IServiceScopeFactory`) using the existing `ScheduledPublishAt` column.
- **Global Exception Handling (`GlobalExceptionHandler`):** Implementing `IExceptionHandler` in `Rum.API` to convert `ValidationException` (`400`), `NotFoundException` (`404`), and `ConflictException` (`409`) into RFC 7807 `ProblemDetails`.
- **Final Testing & Presentation UI (Phase 7):** End-to-end role-based testing in Swagger/Postman and building a lightweight HTML/JS demo frontend.