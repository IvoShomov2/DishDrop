# Rules for working on DishDrop

- Perform only the assigned task. The plan for future features does not authorize their implementation.
- Work on a separate branch for the specific task. If a suitable branch already exists, continue on it.
- Do not commit, push, or merge without an explicit instruction.
- Change only the files needed for the assigned task.
- Do not add features, layers, libraries, a repository framework, or general abstractions without discussion.
- Ask about unspecified product decisions. Do not turn a proposal or an open question into an approved rule.
- Distinguish between current code, the agreed initial working version, and future enhancements.
- The product scope is in the [specification](docs/project-specification.md); deferred ideas are in [future-improvements.md](docs/future-improvements.md).
- The current schema is described in [docs/database.md](docs/database.md) and [docs/database-diagram.md](docs/database-diagram.md). The status of proposed changes is tracked in [docs/database-change-plan.md](docs/database-change-plan.md); do not assume they have been applied without checking the code and migrations.
- Preserve Web/Core/Data and both test projects with their current dependencies. Core does not depend on Web.
- Web contains HTTP/UI and ViewModels/FormModels. Services and their interfaces are in Core, grouped by functionality; DB entities, enums, DataConstants, and the context are in Data.
- Controllers handle HTTP and call services. Business rules and queries to DbContext belong in services. Views display the supplied models.
- The service interface and implementation reside together in `Core/Services/<функционалност>`.
- Do not use DB entities directly as input models for MVC forms.
- Preserve the traditional style: block-scoped namespaces, traditional constructors, readable formatting, `ICollection<T>` with `new List<T>()`, attributes and DataConstants in entities, and additional Fluent API directly in `OnModelCreating` after `base.OnModelCreating`.
- Do not create empty folders, services, or models just for an example structure in the documentation.
- Do not change migrations, data, secrets, or Identity settings as an incidental change. Do not recreate a database or automatically choose to delete existing data.
- Check Git status and preserve unrelated user changes. Do not use reset/clean/force checkout or an automatic stash to remove them.
- Run appropriate checks and report actual results and checks not performed. Do not present schema tests as implemented business processes or coverage of future services.
- For Markdown-only tasks, check content, internal links, and Git diff; a build, tests, and DB connection are not needed.
- School Stage 1 is the concept and technical foundation, distinct from the initial working version. Do not claim approval or access provided by/to the consultant without confirmation.

