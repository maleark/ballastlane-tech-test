# Generative AI Exercise — Task Management RESTful API

## 1. GenAI Workflow, Tooling & Prompt

- **GenAI Coding Tool:** OpenCode Go
- **Model:** Kimi K3.1 Pro
- **Context Engineering (Installed Skills):** Before generating code, I installed and explicitly invoked two domain-specific .NET skills so the agent followed modern ASP.NET Core conventions rather than producing generic boilerplate:
  - `wshobson/agents/dotnet-backend-patterns` (architecture, DI, data access, testing)
  - `dotnet/skills/dotnet-webapi` (controllers, REST semantics, DTOs, OpenAPI, centralized error handling)

### Planning-First Approach
I started in **planning mode** to align on scope before generating files. The model proposed a .NET 10 LTS baseline with RFC 7807 `ProblemDetails`, separate DTOs, OpenAPI, and cancellation-token propagation, and recommended keeping a single well-organized API project rather than over-engineering a multi-project Clean Architecture solution for a small scaffold. It then asked to settle three design choices: **controllers vs. minimal APIs**, **persistence**, and **authentication**.

### Prompt Used

```text
Use the `dotnet-webapi` and `dotnet-backend-patterns` skills as guidance for this implementation.

Let's proceed with these choices for a simple Task Management RESTful API:

1. API Style: Controller-based Web API (`TasksController`) under `/api/v1/tasks` with full CRUD (Create, Read all, Read by ID, Update, Delete).
2. Persistence: Entity Framework Core with SQLite (`AppDbContext`), assuming a basic `User` entity already exists (`Id`, `Email`, `Name`).
3. Authentication: JWT Bearer authentication (`[Authorize]`), so authenticated users can only view and manage their own tasks.
4. Domain Model (`TaskItem`):
   - `Id` (Guid)
   - `Title` (string, required, max 120 chars)
   - `Description` (string?, optional)
   - `Status` (Pending, InProgress, Completed)
   - `DueDate` (DateTimeOffset?, optional)
   - `UserId` (Guid, foreign key to `User`)
5. Keep it as a single well-organized API project (no multi-project Clean Architecture), with separate request/response DTOs, validation, `ProblemDetails`, and `CancellationToken` propagation.

Please generate the representative implementation (Entity, DTOs, `AppDbContext` snippet, Service/Repository if needed, `TasksController`, and relevant `Program.cs` setup) so I can review it for security, edge cases, and validations.
```

---

## 2. AI-Generated Output (Representative Sample)

OpenCode Go scaffolded a compiling `.NET 10` project (`0 warnings, 0 errors`, OpenAPI 3.1.1 verified, and zero vulnerable packages). Below are the key excerpts relevant to authentication and the two findings reviewed below:

```csharp
// Controllers/TasksController.cs (excerpt)
[ApiController]
[Authorize]
[Route("api/v1/tasks")]
public sealed class TasksController(ITaskItemService taskService) : ControllerBase
{
    // Program.cs rejects JWTs whose sub claim is absent or not a GUID.
    private Guid CurrentUserId => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub)!);

    [HttpGet]
    public async Task<ActionResult<TaskItemListResponse>> GetAll(CancellationToken cancellationToken)
    {
        var response = await taskService.GetAllAsync(CurrentUserId, cancellationToken);
        return Ok(response);
    }
}

// Services/TaskItemService.cs (excerpt — unbounded query + SQLite NULLS FIRST)
public async Task<TaskItemListResponse> GetAllAsync(Guid userId, CancellationToken cancellationToken)
{
    var tasks = await dbContext.TaskItems
        .AsNoTracking()
        .Where(task => task.UserId == userId)
        .OrderBy(task => task.DueDate)
        .ThenBy(task => task.Title)
        .Select(ResponseProjection)
        .ToListAsync(cancellationToken);

    return new TaskItemListResponse(tasks);
}

// Program.cs (ProblemDetails traceId setup)
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
    };
});
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

// Middleware/ApiExceptionHandler.cs (excerpt — bypasses IProblemDetailsService)
if (exception is not DbUpdateConcurrencyException) return false;
httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
httpContext.Response.ContentType = "application/problem+json";
await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
{
    Status = StatusCodes.Status409Conflict,
    Title = "Conflict",
    Detail = "The task was modified or deleted by another request. Reload it and retry.",
    Instance = httpContext.Request.Path
}, cancellationToken);
return true;
```

---

## 3. How I Validated the AI's Output

Installing domain-specific skills eliminated common rookie LLM mistakes (such as missing `[Authorize]`, accepting `UserId` in request DTOs, or leaking EF entities). I validated the scaffold by running `dotnet build` (`0 warnings, 0 errors`), verifying the OpenAPI 3.1.1 document, running a package vulnerability audit, and reviewing the generated files line by line.

---

## 4. Key Corrections & Improvements Identified

To keep the review focused on high-impact production gaps rather than over-engineering the scaffold, I prioritized two concrete issues found across the generated files:

| Area | Issue in Generated Code | Impact | Fix Applied |
| :--- | :--- | :--- | :--- |
| **Observability (`ApiExceptionHandler.cs`)** | Writes `ProblemDetails` directly with `WriteAsJsonAsync` instead of delegating to `IProblemDetailsService`. | Bypasses `CustomizeProblemDetails` in `Program.cs`, causing `409 Conflict` responses to silently drop the `traceId` extension. | Inject `IProblemDetailsService` and call `TryWriteAsync(new ProblemDetailsContext { ... })` so every error response stays consistent. |
| **Scalability & Edge Case (`TaskItemService.cs`)** | `GetAllAsync` runs an unbounded `.ToListAsync()` and orders by `.OrderBy(t => t.DueDate)`. | Unbounded queries hurt memory/latency as data grows; in SQLite, `ORDER BY DueDate ASC` places `NULL` due dates **first**, burying urgent tasks under undated ones. | Add clamped pagination (`page`, `pageSize` capped at `100`) and order by `t.DueDate == null` first so undated tasks appear last. |

### Hardened Snippets (Post-Review)

```csharp
// 1. ApiExceptionHandler using IProblemDetailsService (preserves traceId)
internal sealed class ApiExceptionHandler(
    ILogger<ApiExceptionHandler> logger,
    IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DbUpdateConcurrencyException)
            return false;

        logger.LogWarning(exception, "A task was changed concurrently.");
        httpContext.Response.StatusCode = StatusCodes.Status409Conflict;

        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Conflict",
                Detail = "The task was modified or deleted by another request. Reload it and retry.",
                Instance = httpContext.Request.Path
            }
        });
    }
}

// 2. Paginated query with NULLS LAST ordering in TaskItemService
var safePage = Math.Max(1, page);
var safePageSize = Math.Clamp(pageSize, 1, 100);

var tasks = await dbContext.TaskItems
    .AsNoTracking()
    .Where(t => t.UserId == userId)
    .OrderBy(t => t.DueDate == null)
    .ThenBy(t => t.DueDate)
    .ThenBy(t => t.Title)
    .Skip((safePage - 1) * safePageSize)
    .Take(safePageSize)
    .Select(ResponseProjection)
    .ToListAsync(cancellationToken);
```

---

## 5. Authentication, Validations & Edge Cases

- **Authentication & Tenant Isolation:** All `/api/v1/tasks` endpoints require a signed, non-expired JWT (`MapInboundClaims = false`) with a GUID `sub` claim validated in `OnTokenValidated`. Ownership comes strictly from the token—never from the request body—and cross-user lookups return `404 Not Found` to prevent ID enumeration.
- **Input Validation:** Immutable `sealed record` DTOs enforce `[Required]`, `[StringLength]`, and `[EnumDataType]`, while `JsonStringEnumConverter(allowIntegerValues: false)` blocks numeric enum injection (e.g., `"status": 999`). Titles are trimmed and blank descriptions are normalized to `null`.
- **Edge Cases & Next Steps:** `DueDate` values are normalized to UTC for consistent ordering across timezones. Before production, this scaffold would be paired with xUnit and `WebApplicationFactory` tests covering `401` on invalid `sub`, `404` on cross-user access, `400` on invalid enums, pagination bounds, and `409` responses including `traceId`.

## 6. Key Takeaway

Pairing an AI coding agent with official framework skills (`dotnet-webapi`, `dotnet-backend-patterns`) and a planning pass produced idiomatic .NET 10 code with zero build warnings on the first run. Even with a strong baseline, targeted human review remains essential to catch cross-cutting integration gaps like dropped `traceId` metadata and SQLite query edge cases.