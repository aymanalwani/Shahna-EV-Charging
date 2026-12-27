using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Razor;

namespace ChargingStation.Helpers
{
    // UI language: the "lang" cookie (ar or en), set by the language button. Arabic is the default.
    // View text is written in both languages inline: @T("عربي", "English").
    // Controller messages stay Arabic in code and are translated at display time from the dictionary below: @M(ViewBag.Error).
    public static class Lang
    {
        public const string Cookie = "lang";

        public static bool IsEn(HttpContext? context) => context?.Request.Cookies[Cookie] == "en";

        public static string Msg(HttpContext? context, object? message)
        {
            var text = message?.ToString();
            if (string.IsNullOrEmpty(text) || !IsEn(context)) return text ?? "";
            return ToEnglish(text);
        }

        public static string ToEnglish(string ar)
        {
            if (Words.TryGetValue(ar, out var en)) return en;
            foreach (var (pattern, build) in Patterns)
            {
                var m = pattern.Match(ar);
                if (m.Success) return build(m);
            }
            return ar; // Not in the dictionary: show the Arabic rather than nothing
        }

        static string Field(string ar) => Words.TryGetValue(ar, out var en) ? en : ar;

        static readonly (Regex, Func<Match, string>)[] Patterns =
        {
            (new Regex(@"^(.+) لازم يكون (\d+) حرف أو أقل$"), m => $"{Field(m.Groups[1].Value)} must be {m.Groups[2].Value} characters or less"),
            (new Regex(@"^(.+) لازم يكون بين (.+) و (.+)$"), m => $"{Field(m.Groups[1].Value)} must be between {m.Groups[2].Value} and {m.Groups[3].Value}"),
            (new Regex(@"^(.+) مطلوب$"), m => $"{Field(m.Groups[1].Value)} is required"),
            (new Regex(@"^الفترة (.+) متداخلة مع (.+)$"), m => $"Period {m.Groups[1].Value} overlaps with {m.Groups[2].Value}"),
            (new Regex(@"^تم إنشاء حساب العميل (.+) وبدء جلسة الشحن بنجاح$"), m => $"Customer account {m.Groups[1].Value} created and charging started"),
            (new Regex(@"^تم بدء جلسة الشحن للعميل (.+) بنجاح$"), m => $"Charging started for {m.Groups[1].Value}"),
            (new Regex(@"^تم استبدال العرض بنجاح! كود التحقق: (.+)$"), m => $"Reward redeemed! Your code: {m.Groups[1].Value}"),
            (new Regex(@"^يرجى إدخال كمية الطاقة المسحوبة \(kWh\) بين 0 و (\d+)$"), m => $"Enter the energy delivered (kWh) between 0 and {m.Groups[1].Value}"),
            (new Regex(@"^يوجد جلسة شحن جارية لهذه السيارة في محطة (.*)$"), m => $"This car is already charging at {m.Groups[1].Value}"),
        };

        static readonly Dictionary<string, string> Words = new()
        {
            // Field names (used inside InputCheck messages)
            ["الاسم"] = "Name", ["التعليق"] = "Comment", ["العنوان"] = "Title", ["الوصف"] = "Description",
            ["اسم المحطة"] = "Station name", ["الموقع"] = "Location", ["السعر الافتراضي"] = "Default price",
            ["اسم المستوى"] = "Tier name", ["اسم الشريك"] = "Partner name", ["وصف العرض"] = "Reward description",
            ["النقاط المطلوبة"] = "Points required", ["النقاط لكل دينار"] = "Points per dinar", ["اسم الشاحن"] = "Connector name",
            ["الكود"] = "Code", ["مضاعف النقاط"] = "Points multiplier", ["السعر"] = "Price", ["اسم الفترة"] = "Period name",

            // Values shown on pages
            ["وقت عادي"] = "Regular time", ["لا توجد تسعيرة"] = "No pricing", ["وصلت للأعلى"] = "Top tier reached",
            ["لسا ما في مستويات تانية معرّفة"] = "No other tiers defined yet", ["محذوف"] = "Deleted", ["محذوفة"] = "Deleted",

            // Sign-in and passwords
            ["بيانات الدخول غير صحيحة"] = "Incorrect email or password",
            ["الحساب مقفل مؤقتاً بسبب محاولات دخول خاطئة كثيرة. حاول بعد 15 دقيقة"] = "Account locked after too many failed attempts. Try again in 15 minutes",
            ["اشتراك المحطة موقوف، تواصل مع إدارة النظام"] = "The station subscription is paused. Contact the system owner",
            ["يرجى إدخال البريد الإلكتروني"] = "Please enter your email",
            ["الإيميل غير موجود"] = "Email not found",
            ["لم يتم إرسال كود أو انتهت صلاحيته"] = "No code was sent, or it expired",
            ["انتهت صلاحية الكود، اطلب كوداً جديداً"] = "The code expired. Request a new one",
            ["الكود غير صحيح، حاول مرة أخرى"] = "Wrong code, try again",
            ["تجاوزت عدد المحاولات المسموح، اطلب كوداً جديداً"] = "Too many attempts. Request a new code",
            ["تعذّر إرسال الكود لإيميلك حالياً، حاول مرة ثانية لاحقاً"] = "Couldn't send the code right now. Try again later",
            ["كلمتا المرور غير متطابقتين"] = "Passwords don't match",
            ["كلمة المرور لازم تكون من 8 لـ 72 حرف، وفيها حرف ورقم ورمز (مثل @ أو #)"] = "Password must be 8–72 characters with a letter, a digit and a symbol (like @ or #)",
            ["اختر كلمة مرور مختلفة عن المؤقتة"] = "Choose a password different from the temporary one",
            ["تم تغيير كلمة المرور بنجاح"] = "Password changed",
            ["تم تغيير كلمة المرور بنجاح، سجّل دخول بالكلمة الجديدة"] = "Password changed. Sign in with the new one",

            // Accounts and details
            ["البريد الإلكتروني مطلوب، صاحب الحساب بيسجّل دخول فيه"] = "Email is required; the account owner signs in with it",
            ["صيغة البريد الإلكتروني غير صحيحة"] = "Invalid email format",
            ["هذا البريد الإلكتروني مسجل مسبقاً"] = "This email is already registered",
            ["رقم الهاتف مسجل مسبقاً"] = "This phone number is already registered",
            ["رقم الهاتف لازم يكون أرقام بس، من 7 لـ 10 خانات"] = "Phone must be digits only, 7 to 10 long",
            ["تم تحديث البيانات بنجاح"] = "Details updated",
            ["المدير المختار غير موجود أو معطّل"] = "The selected admin doesn't exist or is disabled",
            ["في جلسات شحن جارية بمحطات هالمدير، لازم تخلص قبل التعطيل أو إيقاف الاشتراك"] = "This admin's stations have sessions in progress. They must finish before disabling or pausing",
            ["في جلسات شحن جارية بهاي المحطة، لازم تخلص قبل التعطيل"] = "This station has sessions in progress. They must finish before disabling",
            ["هالموظف عنده جلسات شحن جارية، لازم تخلص قبل التعطيل"] = "This staff member has sessions in progress. They must finish before disabling",

            // Sessions
            ["حدث خطأ، الموظف غير مرتبط بمحطة"] = "Error: this staff account isn't linked to a station",
            ["يرجى إدخال رقم لوحة السيارة"] = "Please enter the plate number",
            ["صيغة اللوحة غير صحيحة. المثال الصحيح: 12-34567"] = "Invalid plate format. Example: 12-34567",
            ["رقم اللوحة مسجل مسبقاً"] = "This plate is already registered",
            ["يوجد جلسة شحن جارية لهذه السيارة بالفعل"] = "This car already has a session in progress",
            ["يرجى إرفاق صورة عداد ماكينة الشحن قبل إنهاء الجلسة"] = "Attach a photo of the charger meter before ending the session",
            ["الصورة غير صالحة: JPG أو PNG أو WEBP فقط، وأقل من 5MB"] = "Invalid image: JPG, PNG or WEBP only, under 5MB",

            // Owner and station admin
            ["أسماء المستويات لازم تكون مختلفة"] = "Tier names must be different",
            ["لازم يكون في مستوى واحد على الأقل"] = "There must be at least one tier",
            ["النقاط لازم تكون أرقام موجبة (الحد الأدنى للمستوى من 0، والبونص من 0 لـ 10000)"] = "Points must be positive (tier minimum from 0, bonus 0 to 10000)",
            ["تم حفظ إعدادات المستويات بنجاح"] = "Tier settings saved",
            ["تم حفظ إعدادات النقاط بنجاح"] = "Points settings saved",
            ["تاريخ البداية لا يمكن أن يكون في الماضي"] = "Start date can't be in the past",
            ["تاريخ الانتهاء لازم يكون بعد تاريخ البداية"] = "End date must be after the start date",
            ["تاريخ الانتهاء لا يمكن أن يكون في الماضي"] = "End date can't be in the past",
            ["ما بتقدر تحذف شريك عنده كوبونات مستبدلة. لإيقافه خلّي تاريخ انتهائه اليوم"] = "You can't delete a partner with redeemed coupons. To stop it, set its end date to today",
            ["هذا الكود مستخدم مسبقاً"] = "This code is already in use",
            ["تم إضافة نوع الشاحن بنجاح"] = "Connector type added",
            ["نوع الشاحن هذا مستخدم بمحطات، لازم يتشال منها أول"] = "This connector type is used by stations. Remove it from them first",
            ["تم حفظ أنواع الشواحن بنجاح"] = "Connector types saved",
            ["وقت البداية والنهاية لازم يكونوا مختلفين"] = "Start and end times must be different",
            ["يوم الأسبوع غير صحيح"] = "Invalid day of week",
            ["لازم تختار تاريخ التسعيرة"] = "Choose the pricing date",
            ["لازم تضيف فترة وحدة على الأقل"] = "Add at least one period",

            // Customer
            ["نقاطك غير كافية لاستبدال هذا العرض"] = "You don't have enough points for this reward",
            ["هذا العرض غير متاح حالياً"] = "This reward isn't available right now",
            ["يرجى اختيار تقييم بين 1 و 5"] = "Choose a rating from 1 to 5",
            ["التعليق لازم يكون 500 حرف أو أقل"] = "Comment must be 500 characters or less",
            ["تم تقييم هذه الجلسة مسبقاً"] = "This session was already reviewed",
            ["شكراً لتقييمك!"] = "Thanks for your review!",
            ["تم إرسال تذكرتك بنجاح"] = "Your ticket was sent",
            ["تم إرسال طلبك بنجاح، سيتم التواصل معك عبر هاتفك قريباً"] = "Request sent. We'll contact you by phone soon",
        };
    }

    // Every Razor view inherits this (via _ViewImports) so T and M are available everywhere
    public abstract class AppPage<TModel> : RazorPage<TModel>
    {
        public bool IsEn => Lang.IsEn(Context);
        public string T(string ar, string en) => IsEn ? en : ar;
        public string M(object? message) => Lang.Msg(Context, message);
    }
}
