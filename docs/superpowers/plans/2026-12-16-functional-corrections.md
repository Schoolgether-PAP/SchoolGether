# SchoolGether functional corrections implementation plan

> **For agentic workers:** Use subagent-driven-development to implement independent tasks, with focused tests and review.

**Goal:** Correct messaging and class creation, improve task creation, add private lesson-plan documents and configurable profile image resizing up to 10 MB.

**Architecture:** Preserve the existing .NET 10 modular Clean Architecture, Blazor WASM, typed API clients and tenant isolation. Reuse existing private learning-file infrastructure and Skia image processing; controllers remain thin.

**Spec:** The user's detailed request of 16 December 2026 in this conversation.

## Global constraints

- Preserve existing data, roles, institution boundaries, Portuguese (Portugal), visual identity and responsive layouts.
- Diagnose before modifying each affected subsystem; pin failures with focused regression tests.
- Preserve idempotent request recovery, account-change guards and existing API compatibility.
- Production deployment requires a fresh backup and actual functional checks; report any untested behaviour explicitly.

## Review focus

- A new teacher without a shared class can communicate only according to existing institution permissions.
- An invalid academic year such as 2024/2027 must identify its field without weakening consecutive-year validation.
- Changing a task's class must clear a subject the teacher cannot use in that class.
- Lesson-plan documents must survive retries and remain inaccessible across institutions and unpublished plans.
- Corrupt/oversized images and abandoned crop drafts must not replace the previous account's photo.

## Tasks

- [ ] 1. Messaging and academic classes: trace Web/API/persistence errors, reproduce with tests, fix causes and precise errors. Files: Conversations modules, AcademicClassEditor/service, relevant integration/Web tests.
- [ ] 2. Profile photos: 10 MB throughout; choose fit/crop, preview/position/zoom before save; bounded server decode, orientation, resize/compression. Files: Identity photo service/validator/controller, Contracts/ApiClient, photo editor/state/resources/CSS/tests.
- [ ] 3. Lesson-plan documents: inspect and reuse Learning file storage, attach multiple allowed files in content, preview metadata/remove/replace, private authorized download, persistence/migration if needed. Files: Learning lesson-plan layers and tests.
- [ ] 4. Tasks/materials: remove only requested empty blocks; always expose authorized create action and select class/subject inside task editor, defaults from filters. Files: CourseworkWorkspace partials, TeachingMaterials.razor and focused Web tests.
- [ ] 5. Integrate and independently review changes, run affected tests, publish API/Web with backups, verify real workflows and document results/limitations.

## Ownership and interface checks

| Tasks | Shared surface | Resolution |
|---|---|---|
| 2, 4 | workspace-chrome.css / index cache version | Root owns final cache versions; photo task confines CSS to photo selectors. |
| 3, 4 | Learning resources / tests | Plan task owns LessonPlans; root owns TeachingMaterials and Coursework. |
| 1, 3 | EF persistence migrations | Notify root before generating any migration; serialize generation. |

## Evidence ledger

Initial repository clean on feature/ux-correcoes-20261215. Screenshot class input 2024/2027 is a hypothesis requiring verification, not a confirmed backend defect. No production changes yet.
