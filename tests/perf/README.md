# اختبارات الأداء (Grafana k6) — Performance tests

## التشغيل

1. ثبّت k6 (مرة واحدة)، ثم افتح Terminal جديد:

```powershell
winget install GrafanaLabs.k6
```

2. شغّل النسخة المحلية من جذر المشروع مع رفع حد تسجيل الدخول (الافتراضي 10 بالدقيقة لكل IP، وكل مستخدمي k6 يطلعون من IP واحد):

```powershell
$env:APP_AUTH_PER_MINUTE='100000'; $env:APP_SEED_DEMO='true'; $env:APP_ADMIN_PASSWORD='Admin12345'; $env:APP_DEMO_PASSWORD='Demo12345'; docker compose -f docker-compose.allinone.yml up -d --build
```

3. من هذا المجلد:

```powershell
.\run.ps1 smoke
```

لا توجّه هذه الاختبارات على سيرفر الإنتاج: تكتب وتحذف بيانات وتضغط الخدمة. وبعد ما تخلص **أوقف النسخة**، لأنها مفتوحة على الشبكة بكلمات مرور تجريبية ومن دون حد فعلي لمحاولات الدخول:

```powershell
docker compose -f docker-compose.allinone.yml down
```

(`down -v` بيمسح كمان قاعدة البيانات التجريبية.)

## الاختبارات

| الأمر | شو بيقيس | الافتراضي | المدة التقريبية |
|---|---|---|---|
| `.\run.ps1 smoke` | كل شي شغال؟ | 20 مستخدم | دقيقة |
| `.\run.ps1 load` | الذروة المتوقعة | 500 مستخدم | 30 دقيقة |
| `.\run.ps1 stress` | فوق الذروة على 4 درجات | حتى 3000 | 30 دقيقة |
| `.\run.ps1 spike` | قفزة مفاجئة وبعدها التعافي | 50 ← 2000 | 8 دقائق |
| `.\run.ps1 breakpoint` | أعلى عدد طلبات/ثانية قبل ما ينكسر (قراءة فقط، بيوقف لحاله) | حتى 2000 req/s | حتى 10 دقائق |
| `.\run.ps1 soak` | التحمّل الطويل: تسريب ذاكرة، استنزاف الاتصالات، تجديد الدخول | 300 مستخدم | ساعتين |
| `.\run.ps1 websocket` | اتصالات SignalR المتزامنة على `/hubs/live` وتوزيع حدث `changed` | 1000 اتصال | 8 دقائق |

التخصيص:

```powershell
.\run.ps1 load -Vus 1000 -Env RAMP=2m,HOLD=10m
```

```powershell
.\run.ps1 soak -Env DURATION=8h
```

متغيرات إضافية: `THINK_S` (وقت التفكير بين الطلبات، الافتراضي ثانية)، `MAX_RPS` و`MAX_VUS` (breakpoint، وخلّي `DURATION` أقل من 14 دقيقة)، `SESSION_S` و`WRITES_PER_S` (websocket)، `TOKEN_MAX_AGE_S`، `DEMO_PASSWORD`، `ADMIN_PASSWORD`.

## خليط المستخدمين

70% قراءة فقط (مدير إنتاج، تخطيط، مدير النظام، أمين مستودع، عامل). 30% مسؤولي مشتريات بينشئوا موردين (تقريباً 20%) وبيعدّلوهم مع `If-Match` (تقريباً 10%). كل بيانات الاختبار بتبدأ بـ `PERF-` وبتنحذف تلقائياً بنهاية الاختبار.

الكتابة محصورة بالموردين، فهي **ما بتقيس** الكتابة على المخزون أو المشتريات أو المهام.

## قراءة النتائج

- بعد التشغيل: تقرير HTML وملف JSON بمجلد `results\`. للوحة حية على <http://localhost:5665> ضيف `-Live`، وسكّر التبويب بالآخر وإلا k6 ما بيخلص.
- الملخص بيعرض p95 لكل endpoint (سطور `http_req_duration{name:...}`)، وحدّها العالي مقصود: للعرض مو للحكم.
- حد اتصالات قاعدة البيانات `Database:MaxPoolSize` (الافتراضي 50، متغير البيئة `Database__MaxPoolSize`). خلّي (عدد نسخ الـ API × الحد) أقل من `max_connections` بـ PostgreSQL. وقبل القياس أوقف أي Containers تانية.
- الاختبارات بتطلب ردود مضغوطة (`Accept-Encoding: gzip`) متل المتصفحات. لإيقافها: `-Env ACCEPT_ENCODING=identity`. أرقام قبل هالتغيير ما بتنقارن مباشرة. وقبل ما تحكم على السيرفر، قيس سرعة الشبكة بين جهاز k6 وبينه.
- **Response time:** ‏`http_req_duration`، وركّز على p95 و p99 مو المتوسط.
- **Throughput:** ‏`http_reqs` (طلب/ثانية).
- **Error rate:** ‏`http_req_failed` و `checks`.
- **WebSocket:** ‏`ws_connect_time` و `ws_messages_received` و `ws_connection_errors`.
- Exit code ‏0 = كل الحدود نجحت، و99 = حد انكسر.

الحدود (`lib/config.js`): أخطاء أقل من 1%، نجاح الفحوصات أكثر من 99%، القراءة p95 أقل من 500ms و p99 أقل من 1500ms، الكتابة p95 أقل من 800ms. هي أهداف مبدئية، عدّلها حسب المطلوب فعلياً.

## تنبيه على الأرقام

k6 والسيرفر وقاعدة البيانات على نفس الجهاز، فبيتنافسوا على المعالج، والبيانات التجريبية صغيرة. النتائج بتصلح للمقارنة بين نسختين من الكود، **مو** لتقدير سعة الإنتاج. إذا معالج k6 قرب من 100% أو ظهر `dropped_iterations` فالأرقام غير موثوقة. لقياس آلاف المستخدمين بدقة شغّل k6 من جهاز تاني (`-BaseUrl https://...`)، وأوقف أي Containers تانية. وعلى Windows قد ينفد عدد منافذ الاتصال عند آلاف الاتصالات من جهاز واحد.

## اختبارات التزامن (race conditions) و500 موظف بحسابات منفصلة

مجلد `concurrency\` (Node.js). كل الأوامر من هذا المجلد، و`ENV_FILE` يشير لملف البيئة تبع النسخة (فيه المنفذ وكلمات المرور). ارفع حد الدخول قبلها (`APP_AUTH_PER_MINUTE`) وأرجعه بعدها.

1. مرة وحدة: 500 موظف اختبار `perf-1..perf-500` بمزيج أدوار مصنع (50% عمال، 15% مدراء إنتاج، 10% تخطيط، 15% مشتريات، 10% مستودع):

```powershell
$env:ENV_FILE='D:\aboSobhy\erp101\.claude\test-8887.env'; node setup-users.mjs
```

2. سيناريوهات السباق (17 سيناريو، دقيقة تقريباً): كل سيناريو بيطلق طلباته بنفس اللحظة، بيعدّ الردود، وبيتحقق من قاعدة البيانات:

```powershell
$env:ENV_FILE='D:\aboSobhy\erp101\.claude\test-8887.env'; node race.mjs
```

R0 دخول 500 معاً · R1 حفظ نفس المكون 50 مرة (lost update) · R2 تعديل مقابل حذف · R3 حذف أب أثناء الإضافة تحته (أيتام) · R4/R5 شطب وإدخال متزامن على بطاقة (الرصيد) · R6/R14/R15 ترقيم PR/TSK/MR · R7 رمز مشروع مكرر · R8 إتمام نفس مرحلة الشراء · R9 مهمة: قبول/أرشفة/حذف معاً · R10 نقرة مزدوجة · R11 حذف مستودع أثناء الإدخال · R12 حذف قسم أثناء إضافة موظفين · R13 500 يفتحون صفحة ثقيلة · R16 إضافة 20 ابن معاً · R17 شطب متزامن على بطاقات مختلفة.

3. حمل مختلط بحسابات منفصلة (500 موظف، كل واحد بصفحات دوره ومعها كتابة على نفس السجلات): `.\run.ps1` ما بيعرفه، شغّله مباشرة:

```powershell
k6 run -e BASE_URL=http://localhost:8887 -e ADMIN_PASSWORD=... --out csv=results\mixed.csv.gz scripts\mixed.js
```

و`scripts\breakpoint-users.js` نفس breakpoint بس موزّع على حسابات كتيرة، حتى ما يوقفه حد التقارير الثقيلة لكل موظف (120 بالدقيقة).

**السجلات:** كل تشغيل بيكتب مجلد بـ `results\` فيه: `requests.jsonl` (سطر لكل طلب: الوقت، السيناريو، الموظف، الرابط، الحالة، رمز الخطأ، المدة)، `summary.json` و`summary.md`. ولمراقبة السيرفر بالتوازي (المعالج، الذاكرة، اتصالات قاعدة البيانات حسب نوع الانتظار، الأقفال المنتظرة، وسجل السيرفر وPostgreSQL كامل بالآخر):

```powershell
$env:RUN_DIR='...\results\<run>'; node monitor.mjs   # بيوقف لما ينعمل ملف STOP بالمجلد
```

و`node analyze-k6.mjs <run dir>` بيحوّل `requests.csv.gz` تبع k6 لجدول لكل رابط (الحالات، p50/p95/p99)، والتعارضات حسب الرمز، وخط زمني كل 30 ثانية، وذروات السيرفر (`analysis.md`).

**المتوقع بعد إصلاحات 2026-12-11:** 18/18 بسيناريوهات السباق، وبالحمل المختلط 0 أخطاء خادم والتعارض الوحيد 412 على حفظ نفس المكون بنسخة قديمة (مقصود).

---

## English summary

k6 suite for the erp101 API and the SignalR hub. Start the all-in-one stack with `APP_AUTH_PER_MINUTE=100000` `APP_SEED_DEMO=true`, `APP_ADMIN_PASSWORD` and `APP_DEMO_PASSWORD` (no defaults; pass the same passwords to k6 if you change them from the test values in `lib/config.js`), then run `.\run.ps1 <smoke|load|stress|spike|breakpoint|soak|websocket> [-Vus N] [-Env KEY=VALUE,...] [-BaseUrl URL]`. HTML and JSON reports land in `results/` (git-ignored). Writes only touch suppliers prefixed `PERF-`, cleaned up in `teardown`. Never run it against production. Stop the stack afterwards: it uses demo passwords and has the login rate limit effectively off. Numbers from a single machine are for regression comparison, not capacity planning.
