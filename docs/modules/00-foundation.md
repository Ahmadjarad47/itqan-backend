# الجزء 00: الأساس — المواصفة

> المرحلة 0 من [خط الإنتاج](../MODULE-PIPELINE.md). الحالة: **المواصفة موافَق عليها، المراحل 1–4 خلصت، بانتظار موافقة التسليم (مرحلة 5)**.
>
> **تفاصيل التنفيذ:** صفحة التوثيق على `/docs`. الـ API بـ Docker على المنفذ 8080، ومع `dotnet run` على 5150. السيناريوهات التسعة متغطية باختبارات `tests/Erp101.IntegrationTests/Foundation`.

## 1. الهدف
بنية مشتركة جاهزة حتى كل جزء بعدها يبلّش مباشرة بجداوله وقواعده، بدون ما يعيد بناء نفس الأشياء.
هالجزء ما فيه جداول عمل ولا روابط عمل.

## 2. شو موجود هلق (من الهيكل اللي انبنى)
| الموجود | الملف |
|---|---|
| معرّفات UUIDv7 من الخادم | `Domain/Common/Entity.cs` |
| ختم الإنشاء والتعديل (مين ومتى) | `IAuditable.cs` + `AuditableEntityInterceptor.cs` |
| `Result` / `Error` وتحويلها لـ problem+json (400/403/404/409/422) | `Error.cs`، `Api/Infrastructure/ResultExtensions.cs` |
| أخطاء التحقق 400 مع خطأ لكل حقل، و500 برسالة عربية | `ValidationBehavior.cs`، `GlobalExceptionHandler.cs` |
| Mediator + سلسلة Logging → Validation → Caching | `Application/Behaviors/*` |
| الترقيم `{ items, page, pageSize, total }` | `PagedList.cs` |
| Redis، Serilog + Seq، `/health` لـ Postgres وRedis | `Infrastructure/DependencyInjection.cs`، `Program.cs` |
| اكتشاف الروابط تلقائياً تحت `/api/v1` | `Api/Endpoints/*` |
| schema لكل مجال | `Persistence/Schemas.cs` |
| اختبارات اتجاه الطبقات | `tests/Erp101.ArchitectureTests` |
| Docker Compose فيه Postgres وRedis وSeq **بدون الـ API** | `docker-compose.yml` |

## 3. شو ناقص (هاد هو شغل الجزء)
| # | العنصر | التفصيل |
|---|---|---|
| A | **سجل التدقيق** | جدول `public.audit_log` (`id`، `entity`، `entity_id`، `action` إضافة/تعديل/حذف، `before` و`after` jsonb، `user_id`، `at`). بيعبّيه interceptor بنفس المعاملة لكل كيان `IAuditable`. SYSTEM-DESIGN §4.2 |
| B | **منع تضارب التعديلات** | عمود `xmin` كـ concurrency token لكل كيان. الرابط بيرجّع `ETag`، والتعديل بيطلب `If-Match`. إذا اختلف: **412** برسالة عربية. إذا ما انبعت `If-Match` على تعديل: **428** |
| C | **صيغة الأخطاء بالعربي** | عناوين problem+json بالعربي (مش "Bad Request")، رسائل FluentValidation الافتراضية بالعربي، وكل خطأ فيه `code` ثابت و`traceId` |
| D | **صفحة توثيق الروابط** | Scalar فوق `/openapi/v1.json` على `/docs`. كل جزء بيطلع كمجموعة (tag) لحاله. بتشتغل حسب الإعداد `OpenApi:Enabled`، مفعّلة بالتطوير |
| E | **الـ API بـ Docker** | `Dockerfile` للـ API، وخدمة `api` بـ `docker-compose.yml`، وبتطبّق الـ migrations عند الإقلاع بالتطوير |
| F | **أول migration** | `Initial`: فيه `audit_log` بس |
| G | **بنية الاختبارات** | `tests/Erp101.Domain.UnitTests` و `tests/Erp101.IntegrationTests` (WebApplicationFactory + Testcontainers لـ Postgres وRedis) مع قاعدة نظيفة لكل اختبار |
| H | **ملف الروابط** | `docs/http/00-foundation.http` (الصحة، التوثيق) كنموذج للأجزاء الجاية |

## 4. الروابط
| الرابط | الرد |
|---|---|
| `GET /health` | 200 `Healthy` إذا Postgres وRedis شغالين، وإلا 503 |
| `GET /openapi/v1.json` | وصف الروابط |
| `GET /docs` | صفحة التوثيق |

## 5. سيناريوهات القبول
1. `docker compose up -d` على جهاز نظيف بيشغّل Postgres وRedis وSeq والـ API، و`GET /health` بيرجّع 200.
2. وقّف Redis ← `/health` بيرجّع 503.
3. `/docs` بتفتح وبتعرض الروابط.
4. رابط مش موجود ← 404 problem+json.
5. خطأ غير متوقع ← 500 بعنوان ورسالة عربية و`traceId`، بدون تفاصيل داخلية.
6. أمر بيفشل بالتحقق ← 400 بعنوان عربي وخطأ عربي لكل حقل.
7. حفظ كيان تجريبي بالاختبار ← سطر بـ `audit_log` بالقيم قبل وبعد.
8. تعديلين على نفس الكيان بنفس الـ ETag ← التاني بياخد 412.
9. `dotnet test` ناجح بالكامل، واختبارات التكامل شغالة على Postgres حقيقي.

## 6. قرارات أخدتها (صحّحني إذا لازم)
- **السيناريوهين 7 و8** بيتجربوا على كيان موجود بمشروع الاختبارات بس، ما بينزل على قاعدة الإنتاج. أول تجربة حقيقية إلهم رح تكون بالجزء 01.
- **صفحة التوثيق Scalar** لأن .NET 10 ما فيه Swagger UI جاهز، وScalar مجانية (MIT).
- **428** إذا التعديل بدون `If-Match`، حتى ما حدا يكتب فوق تعديل غيره بالغلط.
- **التدقيق** بيسجّل كل الكيانات `IAuditable`، وبيتجاهل الحقول الحساسة (كلمات السر) من الجزء 01 وطالع.
- **CI** مش ضمن هالجزء، لأنه ما في مستودع بعيد للـ backend لهلق.
- الـ backend **ما فيه ولا commit لهلق**. أول commit بيكون بمرحلة التسليم لهالجزء.

## 7. مش ضمن الجزء
الدخول والصلاحيات (الجزء 01)، الملفات وSignalR (الجزء 09)، النشر على السيرفر.
