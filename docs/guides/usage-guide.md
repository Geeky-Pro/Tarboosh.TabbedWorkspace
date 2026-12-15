# Tarboosh.TabbedWorkspace — دليل الاستخدام الكامل

مكتبة تبويبات WPF بأسلوب Chrome: تبويبات في شريط العنوان، سحب وفصل لنوافذ عائمة،
تثبيت، إغلاق آمن مع حارس تغييرات غير محفوظة، استعادة تخطيط، ثيمات فاتحة/داكنة
بقيم Chrome الفعلية، ودعم عربي/RTL أصيل. فوقها طبقة **Screen Catalog** تفتح أي
شاشة بسطر واحد.

## ١. التثبيت

المكتبة مشروعان:

| المشروع | المحتوى | الهدف |
|---|---|---|
| `Tarboosh.TabbedWorkspace` | النواة: إدارة التبويبات والنوافذ والحالة، بلا WPF | `net10.0` |
| `Tarboosh.UI` | طبقة WPF: النافذة، الشريط، الثيمات، الكتالوج | `net10.0-windows` |

- **من NuGet** (عند النشر): `dotnet add package Tarboosh.UI` — يسحب النواة معه.
- **مرجع مشروع** أثناء التطوير: أضف `ProjectReference` إلى `Tarboosh.UI.csproj`.
- تطبيق .NET أحدث (11+) يقدر يستهلك مكتبة .NET 10؛ الأقدم (8/9) لا يقدر.

## ٢. أسرع بداية — نافذة تبويبات كاملة

اجعل نافذتك الرئيسية ترث `TabbedWindow`، وضع قائمتك في `ApplicationHeader`
وشريط حالتك في `ApplicationToolbar`، وسجّل شاشاتك مرة واحدة:

```xml
<ui:TabbedWindow x:Class="MyApp.Shell.MainWindow"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:ui="clr-namespace:Tarboosh.UI;assembly=Tarboosh.UI"
    Title="تطبيقي" FlowDirection="RightToLeft">
    <ui:TabbedWindow.ApplicationHeader>
        <Menu><!-- قائمتك الثابتة --></Menu>
    </ui:TabbedWindow.ApplicationHeader>
</ui:TabbedWindow>
```

```csharp
public partial class MainWindow : TabbedWindow
{
    public MainWindow()
    {
        InitializeComponent();
        ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.Dark);

        ScreenCatalog = AppScreens.Create();
        ConfirmUnsavedChangesAsync = ConfirmUnsavedChanges;
        NewTabCommand = new RelayCommand(
            async () => await OpenScreenAsync("sales-invoice", NextInvoice()));

        Loaded += async (_, _) => await OpenScreenAsync("dashboard");
    }
}
```

الشاشات `UserControl` عادية — لا Windows ولا Pages.

## ٣. Screen Catalog — التسجيل مرة والفتح بسطر

```csharp
var catalog = new ScreenCatalog();

catalog.RegisterScreen<DashboardView>("dashboard", screen =>
{
    screen.Title = "الصفحة الرئيسية";
    screen.Icon = ScreenIcon.FromTemplate(badgeTemplate);
    screen.IsPinned = true;
    screen.CanClose = false;
});

catalog.RegisterScreen<SalesInvoiceView, int>("sales-invoice", screen =>
{
    screen.TitleSelector = number => $"فاتورة مبيعات #{number}";
    screen.DuplicatePolicy = DuplicateTabPolicy.AllowMultiple;
});
```

الفتح من أي زر أو قائمة أو اختصار:

```csharp
await OpenScreenAsync("dashboard");              // Singleton: يفعّل الموجود
await OpenScreenAsync("sales-invoice", 42);      // مستند: تبويب لكل رقم
```

قواعد الكتالوج:
- المفتاح المكرر أو غير المعروف يرمي استثناءً؛ نتائج الفتح التشغيلية ترجع قيمة.
- سياسة التكرار: تجاوز التسجيل، ثم افتراضي Singleton، ثم سياسة مساحة العمل.
- الأيقونة من التسجيل لا من الشاشة؛ البيانات الوصفية لا تسكن داخل الـ View.
- حالة المستند: `StateFactory`/`RestoreState` ملك المكتبة، والبارامترات المباشرة
  ملك المستهلك، والتسجيل الصريح يفوز. الحالة تعيش عبر «أُغلق مؤخراً» وإعادة الفتح
  ونقل النوافذ دون إعادة تشغيل المصانع، وتُحرَّر مرة واحدة بالضبط.
- كل نوافذ `WorkspaceManager` واحد تشترك نسخة كتالوج واحدة؛ النوافذ العائمة ترثها.

## ٤. الثيمات والتخصيص

```csharp
ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.Light);
ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.Dark);
ThemeManager.ApplyTheme(Application.Current.Resources, WorkspaceTheme.System);
```

اللوحتان بقيم Chrome الفعلية (داكن: شريط `#202124`، نشط `#35363A`، نص `#E8EAED`؛
فاتح: شريط `#DEE1E6`، نشط أبيض). كل لون وقياس مورد `Workspace.*` يقدر المستهلك
يتجاوزه بعد `ApplyTheme`:

```csharp
resources["Workspace.TabActive"] = Brush("#FFC13E04");        // نشط بلون هويتك
resources["Workspace.TabActiveForeground"] = Brush("#FFFFFFFF");
resources["Workspace.CaptionHeight"] = 40d;                  // ارتفاع الشريط
resources["Workspace.WindowButtonWidth"] = 46d;
resources["Workspace.TabCloseButtonSize"] = 22d;
resources["Workspace.TabHeaderPadding"] = new Thickness(12, 7, 12, 7);
```

قوائم السياق (كليك يمين على تبويب، قائمة كل التبويبات) مدمجة بالثيم: بطاقة
داكنة مدوّرة الحواف بألوان الثيم في الوضعين.

## ٥. سلوك التبويبات والنوافذ

- **سحب وإعادة ترتيب** داخل الشريط مع مؤشر إدراج.
- **فصل (Tear-off)**: سحب التبويب خارجاً يولّد نافذة عائمة بحجم واتجاه المصدر
  (RTL يبقى RTL)، وسحبه راجعاً يدمجه.
- **تثبيت**: تبويب مثبّت بأيقونة دبوس، لا يُغلق فردياً، وإغلاق النافذة يغلقه
  مع البقية بعد سؤال التغييرات غير المحفوظة.
- **حارس غير المحفوظ**: `HasUnsavedChanges` على التبويب + `ConfirmUnsavedChangesAsync`
  على النافذة؛ الرفض يبقي كل شيء كما هو.
- **أُغلق مؤخراً**: إعادة فتح بحالته وملكيته دون إعادة مصانع.
- **حفظ التخطيط**: JSON لاستعادة النوافذ والتبويبات والنشط.
- **ملكية مساحة العمل**: `WorkspaceManager` واحد = نافذة رئيسية واحدة + عائماتها؛
  نوافذ رئيسية متعددة تعني مديرين منفصلين (ADR 0011).

## ٦. تضمين المكوّن داخل نافذة عادية

لو عندك نافذتك الخاصة، ضمّن `TabbedWorkspace` كمكوّن:

```xml
<controls:TabbedWorkspace Manager="{Binding TabManager}"
    ShowWindowChromeControls="False" />
```

أزرار النافذة تختفي تلقائياً خارج `TabbedWindow`.

## ٧. العينات

- `samples/TabbedWorkspace.ConsumerSample` — استهلاك واقعي MVVM + كتالوج + قائمة
  عربية + زر شمس/قمر لتبديل الثيم.
- `src/Tarboosh.TabbedWorkspace.Demo` — الواجهة منخفضة المستوى مباشرة.
- `samples/TabbedWorkspace.PackageConsumerSample` — استهلاك حزم NuGet والتحقق منها.

## ٨. حدود معروفة وخارطة طريق

- حركات فتح/إغلاق/إعادة ترتيب التبويبات بنعومة Chrome: قادمة.
- كثرة التبويبات (انكماش، مثبت أيقونة فقط، أداء): قيد القياس.
- شاشات DPI مختلفة: قيد الاختبار.
- إطار تركيز كيبورد لا يظهر إلا بالتنقل بالكيبورد: قادم.
- القائمة `ApplicationHeader` بالنافذة الرئيسية فقط؛ العائمة شريط تبويبات فقط.
