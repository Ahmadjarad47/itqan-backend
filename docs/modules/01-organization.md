# الجزء 01: الهيكل التنظيمي + الدخول — المواصفة

> المرحلة 0 من [خط الإنتاج](../MODULE-PIPELINE.md). الحالة: **مُسلَّم**.
> الاختبارات: `tests/Erp101.Domain.UnitTests/People` و`tests/Erp101.IntegrationTests/Organization`. الأمثلة: `docs/http/01-organization.http`.
> المرجع: `frontend/src/app/domain/models/{organization,rbac}.ts`، `application/state/{organization,role}.store.ts`،
> `features/admin/{users,roles}`، `infrastructure/seed/{catalog,access}.seed.ts`، `WORKFLOW.md` §2، `SYSTEM-DESIGN.md` §7.

## 1. الهدف
الأقسام والأدوار والموظفين بالخادم، مع تسجيل الدخول الحقيقي والصلاحيات المفروضة من الخادم.
**الموظف هو نفسه المستخدم.** كل الأجزاء الجاية رح تعتمد على هالجزء: مين المستخدم، وشو مسموحله.

## 2. الجداول (schema `people`)
| الجدول | الأعمدة | القيود |
|---|---|---|
| `departments` | `id`، `name`، `icon` + الأختام + `xmin` | `name` فريد (بدون حساسية حالة)، 1–100 حرف |
| `roles` | `id`، `name`، `description`، `color`، `is_system`، `is_administrator`، **`permissions text[]`** + الأختام + `xmin` | `name` فريد، 1–60 حرف؛ `color` بصيغة `#RRGGBB`؛ `permissions` ما بيقبل إلا الصلاحيات العشرين (CHECK)؛ دور مدير واحد بس (فهرس فريد جزئي) |
| `employees` | **هو نفسه جدول مستخدمي Identity**: `Employee : IdentityUser<Guid>`. حقول Identity (`email`، `password_hash`، `lockout_end`، `access_failed_count`، `security_stamp`…) + `name`، `title`، `department_id`، `role_id`، `is_active`، `must_change_password` + الأختام + `xmin` | `email` فريد (`normalized_email`)؛ FK للقسم والدور |
| `employee_claims`، `employee_logins`، `employee_tokens` | جداول Identity المساعدة، بنفس الـ schema | — |
| `refresh_tokens` | `id`، `employee_id`، `token_hash`، `created_at`، `expires_at`، `revoked_at`، `rotated_at` | فهرس فريد على `token_hash` |

- **تعديل عن المواصفة الأولى (أثناء التنفيذ):** صلاحيات الدور صارت عمود `text[]` بجدول `roles` بدل جدول `role_permissions` منفصل.
  السبب: بالجدول المنفصل، تغيير صلاحيات دور ما كان بيغيّر رقم نسخة الدور (ETag)، وما كان بيظهر بسجل التدقيق.
  هيك صار الاثنين شغالين، وقيد CHECK بيضمن إنه ما بينحفظ إلا الصلاحيات العشرين.

- **جدول واحد للموظف والمستخدم**، ما في جدول `users` منفصل. منستعمل `AddIdentityCore<Employee>()` بدون `IdentityRole`، لأن أدوارنا إلها صلاحيات خاصة فيها (جدول `roles` تبعنا).
- المعرّفات UUIDv7. ما في `r-admin` نصّي: دور المدير بيتعرّف بـ `is_administrator = true`، وفي دور واحد بس هيك.
- `password_hash` و`security_stamp` و`concurrency_stamp` و`token_hash` مستثناة من سجل التدقيق.
- **ملاحظة معمارية:** `Employee` ما بيقدر يورث من `Entity` تبعنا (لأنه بيورث من `IdentityUser`). فبياخد نفس الشي بطريقة تانية: بيطبّق `IAuditable`، ورقم النسخة `xmin` بيتضاف إله بالإعداد. وطبقة الـ Domain بتصير معتمدة على حزمة `Microsoft.Extensions.Identity.Stores` الصغيرة (ما فيها EF Core). اختبار الطبقات بيضل بيمنع EF Core وMediator.

## 3. الصلاحيات
- **العشرين نفسها بالضبط** من `rbac.ts` (`dashboard.view` … `admin.fields`)، معرّفة بالكود كثوابت، ومش جدول.
- كل رابط بيعلن صلاحيته، والخادم هو اللي بيرفض (403). الواجهة بتضل تخفي وتُظهر بس.
- صلاحيات المستخدم بتنقرأ من Redis (`perm:{userId}`، 10 دقايق)، وبتنمسح فوراً لما يتعدّل دوره أو صلاحيات دوره أو يتعطّل. **مش جوّا الـ JWT**، حتى أي تعديل يسري فوراً.
- دور المدير عنده كل الصلاحيات دايماً، ولو انضافت صلاحية جديدة بالمستقبل.

## 4. قواعد العمل (من الواجهة الحالية)
| # | القاعدة | الخطأ |
|---|---|---|
| R1 | صلاحيات دور المدير ما بتتعدّل | 422 `Role.AdministratorPermissionsFixed` |
| R2 | الأدوار المدمجة (`is_system`) ما بتنحذف | 422 `Role.SystemRoleCannotBeDeleted` |
| R3 | الدور اللي عليه موظفين ما بينحذف | 409 `Role.HasEmployees` (مع العدد) |
| R4 | لازم يضل **مدير نظام نشط واحد على الأقل**: ممنوع تعطيله أو تغيير دوره إذا هو الأخير | 422 `Employee.LastActiveAdministrator` |
| R5 | ما بتقدر تعطّل حسابك إنت | 422 `Employee.CannotDeactivateSelf` |
| R6 | البريد فريد | 409 `Employee.EmailTaken` |
| R7 | اسم القسم واسم الدور فريدين | 409 `Department.NameTaken` / `Role.NameTaken` |
| R8 | القسم اللي فيه موظفين ما بينحذف | 409 `Department.HasEmployees` |
| R9 | الموظف **ما بينحذف**، بيتعطّل بس (لأن المهام والمستودعات والشجرة رح تأشّر عليه) | — |
| R10 | الموظف المعطّل ما بيقدر يسجّل دخول، وجلساته المفتوحة بتنقطع | 401 |
| R11 | إنشاء دور: صلاحياته بتنسخ من دور تاني إذا انبعت `copyFromRoleId`، وإلا `dashboard.view` بس | — |
| R12 | **ما حدا بيعطي أو بيلمس صلاحيات مو عنده** (مراجعة أمنية 2026-11-28): إضافة موظف أو تغيير دوره أو تفعيله أو تعطيله أو تغيير كلمة سره، وتعديل دور أو صلاحياته أو حذفه أو نسخه، كلها بدها تكون صلاحيات الدور المعني (الحالي والجديد) ضمن صلاحيات اللي عم يعمل العملية. مدير النظام معه كل الصلاحيات فما بيتأثر | 403 `People.BeyondOwnPermissions` |

## 5. الدخول (SYSTEM-DESIGN §7)
- `POST /auth/login` بالبريد وكلمة السر ← **access token** (JWT، 15 دقيقة) بجسم الرد + **refresh token** (7 أيام) بـ cookie `HttpOnly; Secure; SameSite=Strict`.
- `POST /auth/refresh` بيبدّل الـ refresh token بواحد جديد (rotation). إذا انبعت توكن قديم مستعمل: كل جلسات المستخدم بتنلغى (سرقة محتملة).
- قفل الحساب 15 دقيقة بعد 5 محاولات فاشلة. تحديد معدل على `/auth/*` (10 طلبات بالدقيقة لكل IP).
- رسالة الدخول الفاشل وحدة دايماً ("البريد أو كلمة السر غير صحيحة") حتى ما تكشف إذا البريد موجود.
- سياسة كلمة السر: 8 أحرف على الأقل، فيها حرف ورقم.
- **كلمة السر الأولى:** المدير بيحطها لما ينشئ الموظف، والموظف **مجبور يغيّرها** بأول دخول (`mustChangePassword` بيرجع بالـ login و`/me`).

## 6. الروابط (`/api/v1`)
| الرابط | الصلاحية | ملاحظات |
|---|---|---|
| `POST /auth/login` | بدون | `{ email, password }` ← `{ accessToken, expiresAt, mustChangePassword }` |
| `POST /auth/refresh` | cookie | نفس رد الدخول |
| `POST /auth/logout` | مسجّل | بيلغي الـ refresh token |
| `GET /me` | مسجّل | الموظف + دوره + قائمة صلاحياته (عشان الواجهة تبني القائمة) |
| `POST /me/password` | مسجّل | `{ currentPassword, newPassword }`، بيلغي باقي الجلسات |
| `GET /permissions` | مسجّل | الصلاحيات العشرين مجمّعة بأسمائها العربية (متل `PERMISSION_GROUPS`) |
| `GET /departments` | مسجّل | كل الأقسام مع عدد الموظفين |
| `GET /departments/{id}` | مسجّل | + ETag |
| `POST /departments` | `admin.users` | `{ name, icon }` |
| `PUT /departments/{id}` | `admin.users` | If-Match |
| `DELETE /departments/{id}` | `admin.users` | If-Match، R8 |
| `GET /roles` | مسجّل | المدمجة أولاً ثم بالاسم، مع عدد الموظفين |
| `GET /roles/{id}` | مسجّل | + الصلاحيات + ETag |
| `POST /roles` | `admin.roles` | `{ name, description, color, copyFromRoleId? }`، R11 |
| `PUT /roles/{id}` | `admin.roles` | الاسم والوصف واللون، If-Match |
| `PUT /roles/{id}/permissions` | `admin.roles` | `{ permissions: [...] }`، If-Match، R1 |
| `DELETE /roles/{id}` | `admin.roles` | If-Match، R2، R3 |
| `GET /employees` | مسجّل | ترقيم + `?q=` (اسم/مسمى/بريد) و`departmentId` و`roleId` و`active` |
| `GET /employees/{id}` | مسجّل | + ETag |
| `POST /employees` | `admin.users` | `{ name, title, email, departmentId, roleId, password }`، R6 |
| `PUT /employees/{id}` | `admin.users` | الاسم والمسمى والبريد والقسم والدور، If-Match، R4، R6 |
| `POST /employees/{id}/activate` | `admin.users` | If-Match |
| `POST /employees/{id}/deactivate` | `admin.users` | If-Match، R4، R5، R10 |
| `POST /employees/{id}/reset-password` | `admin.users` | `{ newPassword }`، بيرجّع `mustChangePassword = true` وبيقطع جلساته |

## 7. البيانات الأولية
- **دايماً (كل البيئات):** الأدوار الستة من `access.seed.ts` بصلاحياتها، ومستخدم مدير واحد. بريد المدير وكلمة سره الأولى بيجوا من الإعدادات (`Seed:AdminEmail`، `Seed:AdminPassword`)، وإذا ما انحطوا ما بيشتغل الإقلاع بالإنتاج.
- **بالتطوير بس:** الأقسام الـ 11 والموظفين الـ 14 من `catalog.seed.ts`، كلهم بكلمة سر تجريبية من الإعدادات.

## 8. سيناريوهات القبول
1. المدير بيسجّل دخول، `GET /me` بيرجّع الصلاحيات العشرين.
2. بدون توكن ← 401 على أي رابط غير `/auth/login` و`/health` و`/docs`.
3. موظف إنتاج (`tasks.own`، `production.view`) بيحاول `POST /departments` ← 403.
4. المدير بيشيل صلاحية من دور، والموظف اللي عليه بياخد 403 **بالطلب اللي بعده مباشرة** (بدون ما يعيد الدخول).
5. 5 محاولات دخول غلط ← الحساب بيتقفل، والمحاولة السادسة بكلمة السر الصح بترجع 401 برسالة القفل.
6. refresh بيرجّع توكن جديد، واستعمال القديم مرة تانية بيلغي كل الجلسات.
7. موظف جديد بكلمة سر أولى ← `mustChangePassword = true`، وبعد ما يغيّرها بيصير `false`.
8. تعطيل موظف ← ما بيقدر يسجّل دخول، والـ refresh تبعه بيفشل.
9. القواعد R1–R8 كل وحدة بترجع الخطأ المكتوب فوق.
10. تعديل قسم بـ ETag قديم ← 412 (نمط الأساس شغّال على جداول حقيقية).
11. كل تعديل بيظهر بـ `audit_log` مع `user_id` المستخدم الحقيقي، وبدون كلمة السر.
12. `dotnet test` ناجح، والروابط كلها ظاهرة بـ `/docs` تحت مجموعة «الهيكل التنظيمي» و«الدخول».

## 9. قرارات
**حسمها صاحب المشروع:**
- **كلمة السر الأولى:** المدير بيحطها، والموظف مجبور يغيّرها بأول دخول.
- **إدارة الأقسام:** إنشاء وتعديل وحذف تحت صلاحية `admin.users`، بدون صلاحية جديدة (بالواجهة الحالية كانت ثابتة من البيانات الأولية).
- **الموظف هو `IdentityUser` تبع .NET** (جدول واحد). الـ JWT والرسائل العربية منكتبهم نحنا.
- **أسماء الـ schemas** بتضل متل ما هي (`people` للهيكل التنظيمي).

**أخدتها أنا (صحّحني إذا لازم):**
- **القراءة لأي مستخدم مسجّل:** قوائم الأقسام والأدوار والموظفين بتنقرأ من أي مستخدم مسجّل، لأن شاشات كتير بتحتاجها (اختيار المسؤول، إسناد المهام). أما التعديل فبالصلاحية.
- **ASP.NET Core Identity** للكلمات السرية والقفل، بس الـ JWT والـ refresh tokens منكتبهم نحنا (مش Identity API endpoints الجاهزة)، حتى نتحكم بالشكل والرسائل العربية.
- **ما في حذف للموظفين**، بس تعطيل (R9).
- **ما في "نسيت كلمة السر" بالإيميل** هلق، لأنه ما في خادم بريد بالمصنع. المدير بيعمل reset.

## 10. مش ضمن الجزء
تسجيل الدخول بحسابات خارجية (AD/LDAP)، المصادقة الثنائية، "نسيت كلمة السر" بالبريد، سجل الدخول والخروج كتقرير.
