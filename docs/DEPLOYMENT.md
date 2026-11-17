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
cp .env.example .env && nano .env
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

## تحديث لنسخة جديدة
```bash
git pull && docker compose -f docker-compose.prod.yml up -d --build
```
البيانات محفوظة بـ volumes، وما بتنمسح بالتحديث.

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

## ملاحظات
- **`.env` ما بينحط بـ git أبداً** (موجود بـ `.gitignore`).
- **تغيير `JWT_SIGNING_KEY`** بيطلّع كل الناس من النظام.
- **`ADMIN_PASSWORD`** بينقرأ بأول تشغيل بس. المدير لازم يغيّر كلمة السر بأول دخول، وبعدها تغييرها بـ `.env` ما بيأثّر.
- **`OPENAPI_ENABLED=true`** بيفتح التوثيق على `https://<الدومين>/docs`، والروابط نفسها بتضل بدها توكن. خليه `true` إذا الفريق اللي عم يربط محتاجه.
- **الواجهة على دومين تاني؟** كوكي التجديد `SameSite=Strict`، فلازم الواجهة والـ API يكونوا على نفس الموقع (متل `app.company.com` و`api.company.com`). والطلبات من المتصفح بدها إعداد CORS. هاد مش موجود هلق، بينضاف لما نعرف دومين الواجهة.
