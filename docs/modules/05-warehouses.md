# الجزء 05: المستودعات (المستودعات وبطاقات المنتجات والحركات) — المواصفة

> المرحلة 0 من [خط الإنتاج](../MODULE-PIPELINE.md). الحالة: **مُسلَّم** (05أ).
> الاختبارات: `tests/Erp101.Domain.UnitTests/Inventory` و`tests/Erp101.IntegrationTests/Inventory`. الأمثلة: `docs/http/05-warehouses.http`.
> المرجع: `frontend/src/app/domain/models/inventory.ts`، `domain/rules/stock-costing.ts`، `application/state/{inventory,warehouse}.store.ts`،
> `application/use-cases/warehouse.use-case.ts`، `features/warehouse/{items,item-card,movements,warehouse-detail}`،
> `infrastructure/seed/{catalog,warehouse}.seed.ts`، `ERD.dbml` (مجموعة المستودعات).

## 1. الهدف
- **المستودعات:** مستودعات رئيسية وفرعية (شجرة)، ولكل مستودع **رفوف** برموز (MET-01، MET-02…).
- **بطاقة المنتج:** مادة خام أو مستهلكات أو جزء مشترى، برمز ووحدة وحد أدنى وأقصى وطريقة تقييم (FIFO أو المتوسط المرجّح) وهامش ربح، وفئة وتصنيف من قوائم قابلة للتعديل.
- **المخزون حسب المكان:** كمية كل بطاقة على كل رف (أو بالمستودع بدون رف).
- **الحركات:** إدخال، وصرف، وإتلاف، ومناقلة بين مكانين، وتسوية جرد. كل حركة سطر بسجل ما بيتعدّل وما بينحذف، ومنه بتنحسب التكلفة.
- **دفتر الصنف:** تاريخ البطاقة مع الرصيد الجاري والتكلفة بعد كل حركة، والدفعات الباقية مع تواريخ صلاحيتها.

## 2. الجداول (schema `inventory`)
| الجدول | الأعمدة | القيود |
|---|---|---|
| `warehouses` | `id`، `code`، `name`، `address`، `phones`، `manager_id`، `parent_id`، `shelves_revision` + الأختام + `xmin` | `code` فريد؛ `parent_id` FK لنفس الجدول؛ `manager_id` FK اختياري للموظفين |
| `shelves` | `id`، `warehouse_id`، `code`، `name` | (`warehouse_id`, `code`) فريد. جزء من المستودع |
| `catalog_options` | `id`، `list`، `name`، `code` + الأختام + `xmin` | `list` = `category` أو `nature`؛ (`list`, `code`) فريد |
| `materials` | `id`، `code`، `name`، `kind`، `unit`، `min_stock`، `max_stock`، `category_id`، `nature_id`، `cost_method`، `margin_type`، `margin_value`، `notes`، `unit_cost`، `stock_revision` + الأختام + `xmin` | `code` فريد؛ الحدود والهامش ≥ 0 |
| `stock_locations` | `material_id`، `warehouse_id`، `shelf_id`، `quantity` | (`material_id`, `warehouse_id`, `shelf_id`) فريد؛ `quantity` ≥ 0 |
| `stock_movements` | `id`، `material_id`، `type`، `quantity` (بإشارة)، `date`، `at`، `warehouse_id`، `shelf_id`، `unit_cost`، `sell_price`، `source`، `document_no`، `reference`، `expiry_date`، `transfer_id`، `created_by` | ما في تعديل ولا حذف. فهرس على (`material_id`, `date`, `at`) |

- **`unit_cost` بالبطاقة** هو تكلفة الوحدة الحالية، بيتحدّث بعد كل حركة حسب طريقة التقييم. هيك القوائم ما بتحتاج تعيد حساب الدفتر.
- **`stock_revision`** بيزيد مع كل حركة على البطاقة، حتى حركتين بنفس اللحظة على نفس البطاقة ما يخرّبوا الرصيد (وحدة منهم بتفشل وبتنعاد).
- **`supplier_id` و`purchase_id` و`requisition_id`** بالحركات بينضافوا مع أجزائهم (06 والجزء 05ب).

### القوائم
| القائمة | القيم |
|---|---|
| نوع المادة `MaterialKind` | `raw` مادة خام، `consumable` مواد مستهلكة، `purchased` جزء مشترى |
| طريقة التقييم `CostMethod` | `fifo` الوارد أولاً يصرف أولاً، `average` المتوسط المرجّح |
| نوع الهامش | `amount` مبلغ ثابت، `percent` نسبة |
| نوع الحركة `StockMovementType` | `receipt` إدخال، `issue` صرف، `writeoff` إتلاف، `transfer` مناقلة، `adjustment` تسوية. (`consumption` استهلاك عملية بييجي مع 05ب) |
| مصدر الإدخال `ReceiptSource` | `invoice` فاتورة شراء، `opening` رصيد افتتاحي، `return` مرتجع، `other` أخرى. (`supply` طلب توريد بييجي مع 06) |
| مستوى المخزون | `empty` نفد، `low` تحت الحد الأدنى، `ok` طبيعي، `over` فوق الحد الأقصى |

## 3. الصلاحيات
| العملية | الصلاحية |
|---|---|
| كل القراءة | `inventory.view` |
| البطاقات والحركات | `inventory.manage` |
| المستودعات والرفوف والقوائم المنسدلة | `warehouses.manage` |

متل وصف الصلاحيات بالواجهة بالضبط.

## 4. قواعد العمل
| # | القاعدة | الخطأ |
|---|---|---|
| W1 | رمز المستودع فريد، ورمز الرف فريد جوّا مستودعه | 409 |
| W2 | المستودع ما بيصير أب لحاله ولا لحدا من فروعه | 422 `Warehouse.CircularParent` |
| W3 | حذف مستودع: فروعه بتطلع لأبوه (متل الواجهة). وما بينحذف إذا فيه رصيد أو حركات | 409 `Warehouse.HasStock` |
| W4 | الرف اللي عليه رصيد أو إله حركات ما بينحذف (متل المستودع، حتى ما يضيع السجل) | 409 `Shelf.HasStock` |
| W5 | إضافة رفوف دفعة وحدة: `<بادئة>-01`، `-02`… بعد الموجود، ومن 1 لـ 50 | 400 |
| W6 | خيار القائمة المستعمل ببطاقات ما بينحذف | 409 `CatalogOption.InUse` |
| M1 | رمز البطاقة فريد. إذا ما انبعت، الخادم بيقترح `<رمز الفئة>-<رمز التصنيف>-0001` (أول رقم فاضي) | 409 `Material.CodeTaken` |
| M2 | **فحص التكرار:** رابط بيرجع البطاقات اللي اسمها شبيه بالنص المبعوت (نفس خوارزمية الواجهة) | — |
| M3 | الحد الأدنى والأقصى ≥ 0، والأقصى ≥ الأدنى إذا الاتنين أكبر من صفر | 400 |
| M4 | إنشاء البطاقة ممكن يكون معه **رصيد افتتاحي** لكل مكان بسعره، وأماكن تخزين فاضية | — |
| M5 | البطاقة ما بتنحذف إذا إلها حركات | 409 `Material.HasMovements` |
| S1 | الكميات > 0، والأسعار ≥ 0 | 400 |
| S2 | **الصرف والإتلاف والمناقلة ما بيتجاوزوا الرصيد بالمكان.** بدون مكان (صرف): بياخد من الأماكن الأكتر رصيداً أول، وما بيتجاوز الرصيد الكلي | 422 `Stock.Insufficient` |
| S3 | المستودع والرف لازم يكونوا موجودين، والرف تابع لنفس المستودع | 422 |
| S4 | **التكلفة:** الإدخال بسعره. الصرف بتكلفة FIFO (من أقدم دفعة) أو المتوسط المرجّح حسب البطاقة، وتكلفة الصرف بتنحفظ بالحركة. المناقلة ما بتغيّر التكلفة | — |
| S5 | **تسوية الجرد:** بتنبعت الكمية المعدودة بالمكان، والخادم بيسجّل الفرق كحركة. الزيادة بتكلفة الوحدة الحالية | — |
| S6 | **المناقلة** حركتين (خارج من مكان وداخل لمكان) بنفس `transfer_id` | — |
| S7 | الحركات ما بتتعدّل ولا بتنحذف. التصحيح بحركة تانية (تسوية أو مرتجع) | — |
| S8 | تغيير طريقة التقييم بيعيد حساب تكلفة الوحدة من الدفتر | — |

## 5. الروابط (`/api/v1`)
**المستودعات والرفوف**
| الرابط | الصلاحية | ملاحظات |
|---|---|---|
| `GET /warehouses` | `inventory.view` | الشجرة مسطّحة (عمق أولاً) مع العمق والمسار وعدد الرفوف وقيمة المخزون |
| `GET /warehouses/{id}` | `inventory.view` | مع الرفوف + ETag |
| `POST /warehouses` | `warehouses.manage` | `{ code, name, address, phones, managerId?, parentId? }` |
| `PUT /warehouses/{id}` | `warehouses.manage` | If-Match، W2 |
| `DELETE /warehouses/{id}` | `warehouses.manage` | If-Match، W3 |
| `POST /warehouses/{id}/shelves` | `warehouses.manage` | `{ code, name }` أو `{ prefix, count }`. If-Match تبع المستودع |
| `PUT /warehouses/{id}/shelves/{shelfId}` | `warehouses.manage` | If-Match تبع المستودع |
| `DELETE /warehouses/{id}/shelves/{shelfId}` | `warehouses.manage` | If-Match تبع المستودع، W4 |

**القوائم المنسدلة**
| الرابط | الصلاحية | ملاحظات |
|---|---|---|
| `GET /catalog-options` | `inventory.view` | `?list=category|nature` |
| `POST /catalog-options` | `warehouses.manage` | `{ list, name, code }` |
| `PUT /catalog-options/{id}` | `warehouses.manage` | If-Match |
| `DELETE /catalog-options/{id}` | `warehouses.manage` | If-Match، W6 |

**بطاقات المنتجات**
| الرابط | الصلاحية | ملاحظات |
|---|---|---|
| `GET /materials` | `inventory.view` | ترقيم + `?q=` و`kind` و`categoryId` و`warehouseId` (مع فروعه) و`level`. مع الرصيد وتكلفة الوحدة والقيمة والمستوى |
| `GET /materials/{id}` | `inventory.view` | البطاقة مع أماكنها وأرصدتها وسعر البيع (التكلفة + الهامش) + ETag |
| `GET /materials/suggested-code` | `inventory.manage` | `?categoryId=&natureId=` (M1) |
| `GET /materials/similar` | `inventory.view` | `?text=` (M2) |
| `POST /materials` | `inventory.manage` | البطاقة + `opening[]` + `storage[]` (M4) |
| `PUT /materials/{id}` | `inventory.manage` | بيانات البطاقة. If-Match، S8 |
| `DELETE /materials/{id}` | `inventory.manage` | If-Match، M5 |
| `POST /materials/{id}/locations` | `inventory.manage` | تعيين مكان تخزين فاضي |
| `DELETE /materials/{id}/locations` | `inventory.manage` | `?warehouseId=&shelfId=`، بس إذا رصيده صفر |
| `GET /materials/{id}/ledger` | `inventory.view` | دفتر الصنف: الحركات مع الرصيد والتكلفة الجارية، والدفعات الباقية مع صلاحيتها |

**الحركات**
| الرابط | الصلاحية | ملاحظات |
|---|---|---|
| `POST /stock/receipts` | `inventory.manage` | `{ materialId, warehouseId, shelfId?, quantity, unitCost, date, source, documentNo, reference?, expiryDate? }` |
| `POST /stock/issues` | `inventory.manage` | `{ materialId, type: issue|writeoff, warehouseId?, shelfId?, quantity, date, reference, documentNo?, sellPrice? }`. S2 |
| `POST /stock/transfers` | `inventory.manage` | `{ materialId, from: {warehouseId, shelfId?}, to: {…}, quantity, date, reference }`. S2، S6 |
| `POST /stock/adjustments` | `inventory.manage` | `{ materialId, warehouseId, shelfId?, countedQuantity, date, reference }`. S5 |
| `GET /stock/movements` | `inventory.view` | سجل الحركات، الأحدث أول، مرقّم. فلترة `materialId` و`warehouseId` و`type` و`from` و`to` |

الحركات ما إلها If-Match لأنها إضافة لسجل، مش تعديل لسجل موجود. حماية الرصيد من التعارض بتصير بالخادم (`stock_revision`).

## 6. البيانات الأولية
**بالتطوير بس (`Seed:Demo`):**
- المستودعات الستة من `warehouse.seed.ts` (رئيسي، ومعادن، ومستهلكات، وأجزاء مشتراة تحته، وكهرباء، وهيدروليك تحتها) برفوفها.
- القوائم: 5 فئات و5 تصنيفات.
- البطاقات الـ 15 من `catalog.seed.ts`، مع تاريخ حركات واقعي: فاتورتين لكل مكان، وصرف لأغلبها، وبعضها راكد، وبعضها إله تاريخ صلاحية.

## 7. سيناريوهات القبول
1. موظف عنده `inventory.view` بس بيقرأ كل شي، وأي كتابة ← 403. و`inventory.manage` ما بيقدر يعدّل المستودعات (`warehouses.manage`).
2. شجرة المستودعات بترجع بالترتيب مع العمق. نقل مستودع تحت فرع منه ← 422 (W2). حذف مستودع فاضي ← فروعه بتطلع لأبوه (W3).
3. إضافة 3 رفوف بالبادئة `MET` لمستودع فيه `MET-01`، `MET-02` ← `MET-03` لـ `MET-05` (W5).
4. بطاقة بدون رمز ← `RAW-MEC-0001`. فحص التكرار بيلاقي «صاج فولاذي» لما ينبعت «صاج فولاذ 5 مم» (M1، M2).
5. بطاقة جديدة برصيد افتتاحي بمكانين ← الرصيد = المجموع، وتكلفة الوحدة صحيحة (M4).
6. **FIFO:** إدخال 10 بـ 2 و10 بـ 3، صرف 15 ← تكلفة الصرف 35، والباقي 5 بتكلفة 3. **المتوسط:** نفس الحركات ← تكلفة الصرف 37.5 (S4).
7. صرف أكتر من الرصيد بالمكان ← 422 (S2). صرف بدون مكان ← بياخد من الأكتر رصيداً.
8. مناقلة ← حركتين بنفس `transfer_id`، والرصيد الكلي ما تغيّر، والتكلفة ما تغيّرت (S6).
9. تسوية جرد من 100 لـ 97 ← حركة −3 (S5).
10. حذف رف عليه رصيد، أو بطاقة إلها حركات، أو خيار مستعمل ← 409 (W4، M5، W6).
11. حركتين صرف بنفس اللحظة على نفس البطاقة ← الرصيد ما بيصير سالب.
12. كل تعديل بيظهر بـ `audit_log`، و`dotnet test` ناجح، والروابط بـ `/docs` تحت «المستودعات».

## 8. قرارات
**وافق عليها صاحب المشروع:**
- **نقسم الجزء لجزأين.** المستودعات أكبر جزء بالواجهة (المستودعات، والبطاقات، والحركات، والتكلفة، وطلبات الاحتياج، والتقارير، وربطها بالإنتاج). بقترح:
  - **05 (هالمواصفة):** المستودعات والرفوف والقوائم والبطاقات والحركات والتكلفة ودفتر الصنف.
  - **05ب:** طلبات الاحتياج، وتقارير المستودع ولوحته (الراكد، والأكتر حركة، والحرج، وقرب انتهاء الصلاحية)، وربط الإنتاج (المواد الخام كمدخلات للعمليات، والمستهلكات، وخصمها تلقائياً عند الإنجاز، ومواد مكوّنات الشجرة).
- **S2: الرصيد ما بيصير سالب.** الواجهة بتسمح تصرف أكتر من الموجود، وبتسعّر الزيادة بآخر تكلفة، والرصيد بيوقف عند صفر. هيك بيضيع جزء من الكمية المصروفة من الحساب. بقترح الخادم يرفض.

**أخدتها أنا (صحّحني إذا لازم):**
- **الحركات سجل ثابت (S7).** الواجهة كمان ما فيها تعديل ولا حذف للحركات.
- **الرفوف جزء من المستودع:** ETag تبع المستودع (متل الوحدات والموديل بالجزء 02).
- **تكلفة الصرف بتنحفظ بالحركة** وقت الصرف، متل الواجهة، حتى لو تغيّرت الأسعار بعدين ما يتغيّر التاريخ.
- **تسوية الجرد بالكمية المعدودة** بدل فرق موجب أو سالب. أسهل لأمين المستودع، وما بيغلط بالإشارة.

**انضافت وقت التنفيذ:**
- **الصرف بدون مكان بيتسجّل حركة لكل مكان** انسحب منه. الواجهة بتسجّلها حركة وحدة بدون مكان، وهيك سجل كل مستودع ما بيعرف شو طلع منه.
- **تسوية بدون فرق** (المعدود = المسجّل) ← 422 `Stock.NoDifference`، بدل حركة بكمية صفر.
- **حركتين بنفس اللحظة على نفس البطاقة:** وحدة بتنجح، والتانية بترجع 412 وبتنعاد. هيك الرصيد ما بيصير سالب، ومجرّب باختبار.

## 9. مش ضمن الجزء
- طلبات الاحتياج، والتقارير ولوحة المستودع، وربط الإنتاج ← **05ب** (إذا وافقت على التقسيم).
- طلبات التوريد واستلامها من المشتريات، والموردين بالحركات ← الجزء 06.
- ملفات المواصفات ومرفقات الحركات ← الجزء 09.
- الحقول المخصّصة على البطاقات ← الجزء 08.
- تصدير CSV ← الواجهة بتعمله من البيانات.
