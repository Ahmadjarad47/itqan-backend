# الجزء 02: البرامج والمشاريع — المواصفة

> المرحلة 0 من [خط الإنتاج](../MODULE-PIPELINE.md). الحالة: **مُسلَّم**.
> الاختبارات: `tests/Erp101.Domain.UnitTests/Organization` و`tests/Erp101.IntegrationTests/ProgramsProjects`. الأمثلة: `docs/http/02-programs-projects.http`.
> المرجع: `frontend/src/app/domain/models/{program,project}.ts`، `application/state/{program,project}.store.ts`،
> `application/use-cases/project-setup.use-case.ts`، `features/projects/{project-list,hierarchy}`، `infrastructure/seed/{hierarchy,projects}.seed.ts`، `ERD.md` §3.1.

## 1. الهدف
السلسلة: **الشركة ← البرنامج ← المشروع ← الموديل ← الوحدة التسلسلية**.
- **البرنامج** بيجمع مشاريع مرتبطة (مثلاً «برنامج خطوط الإنتاج والنقل»).
- **المشروع** هو منتج لزبون، بكمية إنتاج وتاريخ تسليم. وهو الأساس اللي رح تقعد عليه شجرة المنتج (الجزء 03).
- **الموديل** هو نسخة من منتج المشروع (مثلاً ATL-200.2 «ثماني فوهات مع غطاء آلي»).
- **الوحدة التسلسلية** هي قطعة فعلية من موديل، برقم تسلسلي (ATL-200.2-1) وحالة.

## 2. الجداول (schema `org`)
| الجدول | الأعمدة | القيود |
|---|---|---|
| `company_profile` | `id`، `code`، `name` + الأختام + `xmin` | **سطر واحد بس** (بالواجهة كان إعداد محلي `erp101.company`) |
| `programs` | `id`، `code`، `name`، `description` + الأختام + `xmin` | `code` فريد، 1–20 حرف؛ `name` 1–150 |
| `projects` | `id`، `code`، `name`، `customer`، `program_id`، `production_quantity`، `due_date`، `status` + الأختام + `xmin` | `code` فريد، 1–30؛ `program_id` اختياري (FK)؛ `production_quantity` ≥ 1 (CHECK)؛ `status` من القائمة |
| `project_models` | `id`، `project_id`، `code`، `name`، `description`، `units_revision` + الأختام + `xmin` | `code` فريد على مستوى النظام؛ FK للمشروع |
| `serial_units` | `id`، `model_id`، `serial`، `number`، `status`، `note` + الأختام | `serial` فريد؛ (`model_id`, `number`) فريد |

- بالواجهة الوحدات كانت مصفوفة جوّا الموديل. هون صارت **جدول فرعي** (`SYSTEM-DESIGN.md` §5)، لأنه كل وحدة بتتعدّل حالتها لحالها.
- **الوحدة جزء من الموديل** (aggregate): ما إلها ETag خاص فيها. أي تعديل على وحدة بيغيّر نسخة الموديل، وبيطلب `If-Match` تبع الموديل.
  **تفصيل تنفيذي:** تعديل سطر بجدول الوحدات ما بيغيّر `xmin` تبع سطر الموديل لحاله. فكل عملية على الوحدات بتزيد عمود `units_revision` بالموديل، وهيك بيتغيّر الـ ETag فعلاً، وبيبيّن التعديل بسجل التدقيق.
- **القيم النصية للقوائم** بتنحفظ بقاعدة البيانات وبتمشي بالـ JSON بنفس الشكل (kebab-case: `on-hold`، `in-production`)، متل الواجهة. وبالبحث كمان: `?status=on-hold`.
- **`created_at`** صار من الأختام المشتركة (`AuditableEntity`) بدل حقل يدوي.

### القوائم
| القائمة | القيم |
|---|---|
| حالة المشروع `ProjectStatus` | `planning` قيد التخطيط، `active` قيد التنفيذ، `on-hold` متوقف مؤقتاً، `completed` مكتمل |
| حالة الوحدة `SerialUnitStatus` | `planned` مخططة، `in-production` قيد التصنيع، `testing` قيد الاختبار، `delivered` مُسلّمة |

## 3. الصلاحيات
| العملية | الصلاحية |
|---|---|
| كل القراءة (البرامج، المشاريع، الموديلات، الشجرة، الشركة) | `projects.view` |
| كل الكتابة (إنشاء، تعديل، حذف، الوحدات، الشركة) | `projects.manage` |

متل الواجهة بالضبط: `project-list` و`project-models-panel` بيفحصوا `projects.manage` للتعديل.

## 4. قواعد العمل
| # | القاعدة | الخطأ |
|---|---|---|
| P1 | رمز البرنامج فريد | 409 `Program.CodeTaken` |
| P2 | رمز المشروع فريد | 409 `Project.CodeTaken` |
| P3 | كمية الإنتاج عدد صحيح ≥ 1 | 400 |
| P4 | البرنامج اللي فيه مشاريع ما بينحذف | 409 `Program.HasProjects` (مع العدد) |
| P5 | المشروع بيقدر يكون بدون برنامج، وبيتنقل بين البرامج بأي وقت | — |
| P6 | **المشروع بينحذف بس وهو `planning`** (قيد التخطيط)، ومعه موديلاته ووحداته | 422 `Project.NotDeletable` |
| P7 | رمز الموديل فريد. إذا ما انبعت، الخادم بيقترح `<رمز المشروع>.<n>` (متل `nextCode` بالواجهة) | 409 `ProjectModel.CodeTaken` |
| P8 | إضافة وحدات: من 1 لـ 50 دفعة وحدة، ترقيمها بيكمّل بعد أكبر رقم موجود: `<رمز الموديل>-<n>` | 400 |
| P9 | الرقم التسلسلي فريد على مستوى النظام، وما بيتغيّر إذا تغيّر رمز الموديل بعدين | — |
| P10 | الموديل بينحذف مع كل وحداته | — |
| P11 | حالة الوحدة بتتغيّر لأي حالة من القائمة (متل الواجهة) | 400 إذا قيمة غلط |

## 5. الروابط (`/api/v1`)
| الرابط | الصلاحية | ملاحظات |
|---|---|---|
| `GET /company` | `projects.view` | `{ code, name }` + ETag |
| `PUT /company` | `projects.manage` | If-Match |
| `GET /hierarchy` | `projects.view` | الشجرة كاملة: الشركة ← البرامج ← المشاريع ← الموديلات (مع عدد الوحدات بكل حالة)، وفيها المشاريع بدون برنامج. لشاشة `hierarchy-chart` |
| `GET /programs` | `projects.view` | مرتبة بالرمز، مع عدد المشاريع |
| `GET /programs/{id}` | `projects.view` | + ETag |
| `POST /programs` | `projects.manage` | `{ code, name, description }` |
| `PUT /programs/{id}` | `projects.manage` | If-Match |
| `DELETE /programs/{id}` | `projects.manage` | If-Match، P4 |
| `GET /projects` | `projects.view` | ترقيم + `?q=` (رمز/اسم/زبون) و`programId` و`status`، مرتبة بالرمز |
| `GET /projects/{id}` | `projects.view` | + ETag |
| `POST /projects` | `projects.manage` | `{ code, name, customer, programId?, productionQuantity, dueDate }` ← الحالة `planning` |
| `PUT /projects/{id}` | `projects.manage` | الاسم، الزبون، البرنامج، الكمية، التاريخ، الحالة. If-Match |
| `DELETE /projects/{id}` | `projects.manage` | If-Match، P6 |
| `GET /projects/{id}/models` | `projects.view` | موديلات المشروع مع وحداتها |
| `POST /projects/{id}/models` | `projects.manage` | `{ code?, name, description }`، P7 |
| `GET /models/{id}` | `projects.view` | الموديل مع وحداته + ETag |
| `PUT /models/{id}` | `projects.manage` | الرمز والاسم والوصف. If-Match |
| `DELETE /models/{id}` | `projects.manage` | If-Match، P10 |
| `POST /models/{id}/units` | `projects.manage` | `{ count }` (1–50). If-Match، P8 |
| `PUT /models/{id}/units/{unitId}` | `projects.manage` | `{ status, note }`. If-Match تبع الموديل |
| `DELETE /models/{id}/units/{unitId}` | `projects.manage` | If-Match تبع الموديل |

## 6. البيانات الأولية
- **دايماً:** سطر الشركة (`Seed:CompanyCode`، `Seed:CompanyName`، والافتراضي `RAD` / «الشركة» متل الواجهة).
- **بالتطوير بس (`Seed:Demo`):** البرنامجين A وB، والمشاريع الثلاثة (ATL-200، HP-50، CV-12) بزباينها وكمياتها وحالاتها، والموديلات الستة بوحداتها من `hierarchy.seed.ts` و`projects.seed.ts`.

## 7. سيناريوهات القبول
1. موظف عنده `projects.view` بس بيقرأ كل شي، وأي كتابة بترجع 403.
2. إنشاء برنامج ومشروع تحته، والمشروع بيظهر بـ `GET /hierarchy` تحت البرنامج.
3. نقل المشروع لبرنامج تاني أو لـ «بدون برنامج» (P5).
4. رمز مكرر للبرنامج أو المشروع أو الموديل ← 409 (P1، P2، P7).
5. حذف برنامج فيه مشاريع ← 409، وبعد ما ينقلوا ← بينحذف (P4).
6. حذف مشروع `active` ← 422. حذف مشروع `planning` ← بينحذف مع موديلاته ووحداته (P6).
7. موديل بدون رمز ← بياخد `<رمز المشروع>.<n>` (P7).
8. إضافة 3 وحدات لموديل فيه `-1` و`-2` ← `-3` و`-4` و`-5`. بعد حذف `-4` وإضافة وحدة ← `-6` (P8).
9. تعديل حالة وحدة بـ ETag قديم للموديل ← 412.
10. كمية إنتاج 0 أو سالبة ← 400 بالعربي (P3).
11. كل تعديل بيظهر بـ `audit_log` (برنامج، مشروع، موديل، وحدة).
12. `dotnet test` ناجح، واختبارات البنية ناجحة، والروابط بـ `/docs` تحت «البرامج والمشاريع».

## 8. قرارات
**حسمها صاحب المشروع:**
- **حذف المشروع بس وهو قيد التخطيط (P6)**، ومعه كل شي تحته.
- **حالة المشروع حرّة**: أي حالة لأي حالة، متل الواجهة.

**أخدتها أنا (صحّحني إذا لازم):**
- **جذر شجرة المنتج (`rootNodeId`) مش بهالجزء.** بالواجهة، إنشاء المشروع بيعمل معه عقدة المستوى 0 بالشجرة، ومعها التخصص والوصف والصورة. هالشي رح ينضاف بالجزء 03: لما ينعمل مشروع، الجزء 03 بيعمل جذره تلقائياً (domain event `ProjectCreated`).
  نفس الشي للحذف: هلق المشروع بينحذف مع موديلاته بس. والأجزاء الجاية (الشجرة، المسارات، المهام، المشتريات) كل واحد بيضيف حذف بياناته لما يجي دوره.
- **تعديل الوحدة بيطلب ETag الموديل**، لأن الوحدة جزء منه، حتى ما يتعارض تعديلين على نفس الموديل.
- **رمز الموديل والرقم التسلسلي فريدين على مستوى النظام**، مش بس جوّا المشروع، لأنهم بيتطبعوا على القطع.

## 9. مش ضمن الجزء
شجرة المنتج وجذرها (03)، الصور والمرفقات (09)، الحقول المخصصة على المشروع (08)، تقارير التكلفة والتقدم.
