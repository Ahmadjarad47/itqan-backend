# النشر على سيرفر Ubuntu

الملفات: `docker-compose.prod.yml`، `deploy/Caddyfile`، `.env.example`.

```
الإنترنت ──443──► Caddy (HTTPS تلقائي) ──► api:8080 ──► postgres، redis، seq
```
- **Caddy بس** مفتوح من برّا (80 و443). بيطلّع شهادة Let's Encrypt لحاله وبيجدّدها.
- الـ API وPostgreSQL وRedis **ما إلهم ولا بورت برّا**، بيحكوا مع بعض من جوّا شبكة Docker.
- Seq (السجلات) مفتوح على `127.0.0.1:5341` بس، وبتوصله بنفق SSH.
- الـ migrations بتنطبّق لحالها كل ما يقوم الـ API. والمدير والشركة بينعملوا بأول تشغيل بس.

## قبل ما تبلّش
1. **دومين** (متل `api.company.com`) عليه سجل DNS من نوع A مأشّر على عنوان IP تبع السيرفر.
2. **البورتات 80 و443 مفتوحة** بجدار الحماية تبع مزوّد السيرفر.

## أول مرة
تثبيت Docker على السيرفر:
```bash
curl -fsSL https://get.docker.com | sudo sh
```
```bash
sudo usermod -aG docker $USER && newgrp docker
```
جدار الحماية: SSH وHTTP وHTTPS بس:
```bash
sudo ufw allow OpenSSH && sudo ufw allow 80 && sudo ufw allow 443 && sudo ufw enable
```
> Docker بينشر البورتات من غير ما يمرق على ufw. وهون ما في بورت منشور غير تبع Caddy، فما في مشكلة.

نسخ الكود وتعبئة الإعدادات:
```bash
git clone <رابط الريبو> erp101-backend && cd erp101-backend
```
```bash
cp .env.example .env && chmod 600 .env && nano .env
```
كل سر لازم يكون قيمة عشوائية، بتطلّعها بهالأمر:
```bash
openssl rand -base64 48
```

التشغيل:
```bash
docker compose -f docker-compose.prod.yml up -d --build
```

التحقق:
```bash
curl https://api.company.com/health
```

## تحديث لنسخة جديدة (أمر واحد من جهازك)
اعمل commit لتعديلاتك، وبعدين من PowerShell بمجلد المشروع:
```bash
powershell -ExecutionPolicy Bypass -File .\deploy\deploy.ps1 -Server khattab@192.168.88.198 -Internal
```
(`-Internal` للسيرفر الداخلي. لسيرفر عليه دومين عام شيلها.)

| الخطوة | وين | شو بيصير |
|---|---|---|
| 1 | جهازك (`deploy.ps1`) | بيتأكد إنه ما في تعديلات مش محفوظة. بيرفع آخر commit بس |
| 2 | جهازك | `git archive` ← ملف `tar.gz` ← `scp` للسيرفر |
| 3 | السيرفر | بيفك الملفات فوق القديمة. `.env` ما بيتأثر لأنه مش بـ git |
| 4 | السيرفر (`update.sh`) | نسخة احتياطية لقاعدة البيانات بـ `~/erp101-backups`، وبيضل آخر 10 بس |
| 5 | السيرفر | `docker compose up -d --build`: بيبني صورة الـ API وبيبدّلها. الـ migrations بتنطبّق لحالها |
| 6 | السيرفر | بيستنى `/health` لدقيقتين. إذا ما ردّ، بيطبع سجل الـ API وبيفشل |

البيانات محفوظة بـ volumes، وما بتنمسح بالتحديث. بدون مفتاح SSH، رح ينسألك كلمة السر مرتين (scp وssh).

**إذا النسخة الجديدة خربت قاعدة البيانات:** رجّع آخر نسخة احتياطية (شوف «النسخ الاحتياطي»)، وبعدين ارفع الـ commit القديم.

## السجلات
```bash
docker compose -f docker-compose.prod.yml logs -f api
```
أو افتح Seq من جهازك بنفق SSH، وبعدها روح على http://localhost:5341:
```bash
ssh -L 5341:127.0.0.1:5341 user@server
```

## النسخ الاحتياطي لقاعدة البيانات
```bash
docker compose -f docker-compose.prod.yml exec -T postgres pg_dump -U erp101 -Fc erp101 > erp101-$(date +%F).dump
```
الاسترجاع:
```bash
docker compose -f docker-compose.prod.yml exec -T postgres pg_restore -U erp101 -d erp101 --clean < erp101-YYYY-MM-DD.dump
```

## الملفات والتحديث الفوري (الجزء 09)
- **تخزين المرفقات:** خدمة `storage` (SeaweedFS، واجهة S3) بتشتغل مع باقي الحاويات وما بتنفتح لبرّا. بياناتها بـ volume اسمه `storagedata`. حط `STORAGE_ACCESS_KEY` و`STORAGE_SECRET_KEY` بـ `.env`.
- **أي خدمة S3 بتنفع** (MinIO، AWS، غيرها): عدّل `Storage__Endpoint` و`Storage__AccessKey` و`Storage__SecretKey` و`Storage__Bucket` للـ api. الباكت بينعمل لحاله أول استخدام.
- **إذا الخدمة واقفة:** رفع وتنزيل الملفات بيرجع `503`، وباقي النظام بيضل يشتغل.
- **حجم الملف:** 50 ميغا بالافتراض (`Files__MaxBytes`).
- **النسخ الاحتياطي:** الملفات مش بقاعدة البيانات. خود نسخة من الـ volume `storagedata` مع الـ dump.
- **التحديث الفوري:** SignalR على `/hubs/live` (WebSocket). Caddy بيمرّره من غير إعداد إضافي، وكل نسخ الـ api بتتشارك عبر Redis.

## سيرفر داخلي (عنوان IP، بدون دومين)
- **`API_DOMAIN`** = عنوان IP تبع السيرفر (متل `192.168.88.198`).
- **الشهادة:** Caddy بيعملها من شهادة جذر محلية تبعه (`deploy/Caddyfile.internal`)، لأن Let's Encrypt ما بيعطي شهادات لعناوين داخلية.
- **البورت:** إذا 80 و443 مستعملين لتطبيق تاني عالسيرفر، Caddy بيشتغل على `HTTPS_PORT`، والافتراضي `8443`. الرابط بيصير `https://192.168.88.198:8443`.

التشغيل بملفين: ملف الإنتاج، وفوقه ملف السيرفر الداخلي:
```bash
docker compose -f docker-compose.prod.yml -f docker-compose.internal.yml up -d --build
```
كل أوامر `docker compose` بعدين بتاخد نفس الـ `-f` التنتين.

**حتى المتصفح يثق بالشهادة:** طلّع الشهادة الجذرية من السيرفر:
```bash
docker compose -f docker-compose.prod.yml -f docker-compose.internal.yml cp caddy:/data/caddy/pki/authorities/local/root.crt ~/caddy-root.crt
```
بعدها على كل جهاز ويندوز رح يفتح النظام، اسحبها لعنده:
```bash
scp khattab@192.168.88.198:~/caddy-root.crt .
```
وثبّتها: دبل كليك ← Install Certificate ← Local Machine ← Trusted Root Certification Authorities.
الشهادة الجذرية محفوظة بـ volume اسمه `caddydata`. إذا انمسح، بتنعمل شهادة جديدة، ولازم تثبّتها من جديد.

## الواجهة (تطبيق الويب)
- Caddy بيقدّم الواجهة المبنية من مجلد `web/` ويمرّر `/api` و`/hubs` و`/health` و`/docs` للـ API، فالواجهة والـ API على نفس العنوان (كوكي التجديد `SameSite=Strict` بدها هيك، وما بدنا CORS).
- التحديث بأمر واحد من جهازك، مع بناء الواجهة:
  ```powershell
  .deploydeploy.ps1 -Server khattab@192.168.88.198 -Internal -Frontend D:aboSobhyerp101rontend
  ```
  السكربت بيشغّل `npm ci` و`ng build`، بينسخ الناتج لمجلد `web/` عالسيرفر، وبعدها بيحدّث الباقي. بدون `-Frontend` بيضل شغّال الـ API والواجهة القديمة.
- مجلد `web/` مش بـ git (بيجي من بناء الواجهة).

## كل التطبيق بحاوية وحدة (الواجهة + الـ API + قاعدة البيانات)
للتجربة والعروض والسيرفرات الصغيرة. بالحاوية: الواجهة (Caddy) + الـ API + PostgreSQL + Redis + مخزن الملفات، وكلها تحت supervisord.
```powershell
$env:APP_ADMIN_PASSWORD='<كلمة سر قوية>'; docker compose -f docker-compose.allinone.yml up -d --build      # http://localhost:8090  (admin@factory.example)
```
- **ما في كلمات سر افتراضية:** `APP_ADMIN_PASSWORD` إجباري بأول تشغيل (volume فاضي)، والمدير بينجبر يغيّرها بأول دخول. إذا ناقص، الحاوية بترفض تقلّع والسبب بيطلع بـ `docker compose -f docker-compose.allinone.yml logs`.
- **البيانات التجريبية اختيارية:** `APP_SEED_DEMO=true` مع `APP_DEMO_PASSWORD=...` (الاتنين مطلوبين مع كل `up` طول ما هي مفعّلة). بوضع التجربة المدير **ما بينجبر** يغيّر كلمة سره، فلا تستعمله على سيرفر حقيقي.
- **توثيق الـ API (`/docs`)** مطفي افتراضياً؛ `APP_OPENAPI_ENABLED=true` بيفتحه.
- **للإنتاج:** `APP_ADMIN_PASSWORD=...` و`APP_DOMAIN=<عنوان السيرفر>` (بيفتح HTTPS على 8443 بشهادة Caddy المحلية؛ كوكي التجديد Secure فبدون HTTPS ما بيشتغل إلا على localhost).
- **نسخة قديمة شغّلتها بالقيم الافتراضية؟** تغيير الإعدادات ما بيغيّر كلمات السر المخزّنة بقاعدة البيانات: غيّر كلمة سر المدير وعطّل الموظفين التجريبيين من التطبيق، أو امسح البيانات بـ `down -v` (بيمسح كل شي) وابدأ من جديد.
- **البيانات:** كلها بـ volume واحد `erp101-data` (قاعدة البيانات، الملفات، Redis، والأسرار اللي بتنولّد لحالها أول مرة). `down` بيبقيها و`down -v` بيمسحها. جرّبت: إيقاف وتشغيل الحاوية وكل البيانات والملفات رجعت.
- **محاولات الدخول:** 10 بالدقيقة (`APP_AUTH_PER_MINUTE` لرفعها وقت الاختبارات).
- **البناء:** الواجهة بتجي من مجلد `../erp101/frontend` (named build context).
- بتناسب تطبيق واحد على سيرفر واحد؛ لو بدك توسّع كل جزء لحاله استعمل `docker-compose.prod.yml`.

## ملاحظات
- **`.env` ما بينحط بـ git أبداً** (موجود بـ `.gitignore`).
- **تغيير `JWT_SIGNING_KEY`** بيطلّع كل الناس من النظام.
- **`ADMIN_PASSWORD`** بينقرأ بأول تشغيل بس. المدير لازم يغيّر كلمة السر بأول دخول، وبعدها تغييرها بـ `.env` ما بيأثّر.
- **`OPENAPI_ENABLED=true`** بيفتح التوثيق على `https://<الدومين>/docs`، والروابط نفسها بتضل بدها توكن. خليه `true` إذا الفريق اللي عم يربط محتاجه.
- **الواجهة على دومين تاني؟** كوكي التجديد `SameSite=Strict`، فلازم الواجهة والـ API يكونوا على نفس الموقع (متل `app.company.com` و`api.company.com`). والطلبات من المتصفح بدها إعداد CORS. هاد مش موجود هلق، بينضاف لما نعرف دومين الواجهة.

## ترقية الأمان: قبل نشر هذه النسخة

- **الكل بيسجّل دخول من جديد مرة وحدة** (جلسات التجديد القديمة صارت غير صالحة).
- **`.env`:** ضيف `SEQ_ADMIN_PASSWORD`، وتأكد إن `JWT_SIGNING_KEY` مش القيمة المثال (التطبيق ما بيقلع فيها)، و`chmod 600 .env`.
  Seq يلي عنده بيانات من قبل: فعّل المصادقة من Settings > Users.
- **all-in-one:** رابط HTTP صار على الجهاز نفسه فقط. باقي أجهزة الشبكة لازم `APP_DOMAIN` وHTTPS.
- **فحص الصحة:** `/health` بيقول إن الخدمة شغالة فقط، و`/health/ready` (من داخل السيرفر) بيفحص قاعدة البيانات وRedis.
- **قواعد جديدة** ممكن ترفض إدخال كان مقبول: حركة مخزون بتاريخ مستقبلي، أو صرف بتاريخ ما كان فيه رصيد كافي، وأرقام فوق الحدود.
  افحص البيانات القديمة قبل النشر، ولازم يرجع الاستعلامان صفر:

```sql
SELECT count(*) FROM inventory.stock_movements WHERE abs(quantity) > 99999999 OR unit_cost > 999999999;
SELECT count(*) FROM bom.nodes WHERE quantity > 99999999;
```
