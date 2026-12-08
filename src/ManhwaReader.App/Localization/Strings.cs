using System.Globalization;
using System.Windows;

namespace ManhwaReader.App.Localization;

/// <summary>Lingua disponibile nel selettore.</summary>
public sealed record LanguageOption(string Code, string NativeName);

/// <summary>
/// Testi dell'interfaccia in undici lingue. Ogni riga contiene la stessa frase in tutte le
/// lingue nell'ordine di <see cref="Languages"/>: si mantiene così un solo punto da aggiornare.
/// </summary>
public static class Strings
{
    public static readonly LanguageOption[] Languages =
    {
        new("it", "Italiano"),
        new("en", "English"),
        new("zh", "中文"),
        new("hi", "हिन्दी"),
        new("es", "Español"),
        new("fr", "Français"),
        new("ar", "العربية"),
        new("bn", "বাংলা"),
        new("ru", "Русский"),
        new("pt", "Português"),
        new("ur", "اردو"),
    };

    private static int _index;

    public static string Code => Languages[_index].Code;

    public static bool IsRightToLeft => Code is "ar" or "ur";

    public static FlowDirection FlowDirection =>
        IsRightToLeft ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    public static void SetLanguage(string? code)
    {
        for (var i = 0; i < Languages.Length; i++)
        {
            if (!string.Equals(Languages[i].Code, code, StringComparison.OrdinalIgnoreCase)) continue;
            _index = i;
            return;
        }

        _index = 0;
    }

    /// <summary>Verifica che ogni frase abbia una traduzione per tutte le lingue.</summary>
    public static IReadOnlyList<string> Validate()
    {
        var issues = new List<string>();

        foreach (var (key, row) in Table)
        {
            if (row.Length != Languages.Length) issues.Add($"{key}: {row.Length}/{Languages.Length}");
        }

        return issues;
    }

    public static string Get(string key)
    {
        if (!Table.TryGetValue(key, out var row)) return key;

        // Se manca una traduzione si ripiega sull'inglese, poi sulla chiave.
        if (_index < row.Length) return row[_index];
        return row.Length > 1 ? row[1] : key;
    }

    public static string Format(string key, params object?[] arguments) =>
        string.Format(CultureInfo.InvariantCulture, Get(key), arguments);

    private static readonly Dictionary<string, string[]> Table = new()
    {
        ["viewer.empty"] = new[]
        {
            "Apri un capitolo dal pannello a sinistra",
            "Open a chapter from the panel on the left",
            "从左侧面板打开一个章节",
            "बाएँ पैनल से एक अध्याय खोलें",
            "Abre un capítulo desde el panel de la izquierda",
            "Ouvrez un chapitre depuis le panneau de gauche",
            "افتح فصلاً من اللوحة اليسرى",
            "বাঁ দিকের প্যানেল থেকে একটি অধ্যায় খুলুন",
            "Откройте главу на панели слева",
            "Abra um capítulo no painel à esquerda",
            "بائیں پینل سے کوئی باب کھولیں",
        },
        ["viewer.opening"] = new[]
        {
            "Apertura di {0}…",
            "Opening {0}…",
            "正在打开 {0}…",
            "{0} खोला जा रहा है…",
            "Abriendo {0}…",
            "Ouverture de {0}…",
            "جارٍ فتح {0}…",
            "{0} খোলা হচ্ছে…",
            "Открытие {0}…",
            "Abrindo {0}…",
            "{0} کھولا جا رہا ہے…",
        },
        ["viewer.progress"] = new[]
        {
            "Lettura tavole {0}/{1}…",
            "Reading pages {0}/{1}…",
            "正在读取第 {0}/{1} 页…",
            "पृष्ठ पढ़े जा रहे हैं {0}/{1}…",
            "Leyendo páginas {0}/{1}…",
            "Lecture des pages {0}/{1}…",
            "جارٍ قراءة الصفحات {0}/{1}…",
            "পৃষ্ঠা পড়া হচ্ছে {0}/{1}…",
            "Чтение страниц {0}/{1}…",
            "Lendo páginas {0}/{1}…",
            "صفحات پڑھی جا رہی ہیں {0}/{1}…",
        },
        ["viewer.unreadable"] = new[]
        {
            "Tavola non leggibile: {0}",
            "Page cannot be read: {0}",
            "无法读取页面：{0}",
            "पृष्ठ पढ़ा नहीं जा सकता: {0}",
            "No se puede leer la página: {0}",
            "Page illisible : {0}",
            "لا يمكن قراءة الصفحة: {0}",
            "পৃষ্ঠাটি পড়া যাচ্ছে না: {0}",
            "Не удалось прочитать страницу: {0}",
            "Não foi possível ler a página: {0}",
            "صفحہ پڑھا نہیں جا سکتا: {0}",
        },
        ["browser.thisPc"] = new[]
        {
            "Questo PC", "This PC", "此电脑", "यह पीसी", "Este equipo", "Ce PC",
            "هذا الكمبيوتر", "এই পিসি", "Этот компьютер", "Este computador", "یہ کمپیوٹر",
        },
        ["browser.tip.up"] = new[]
        {
            "Cartella superiore (Backspace)",
            "Parent folder (Backspace)",
            "上级文件夹（Backspace）",
            "ऊपरी फ़ोल्डर (Backspace)",
            "Carpeta superior (Retroceso)",
            "Dossier parent (Retour arrière)",
            "المجلد الأعلى (Backspace)",
            "উপরের ফোল্ডার (Backspace)",
            "Родительская папка (Backspace)",
            "Pasta superior (Backspace)",
            "اوپر کا فولڈر (Backspace)",
        },
        ["browser.tip.prefs"] = new[]
        {
            "Preferenze (Ctrl+,)",
            "Preferences (Ctrl+,)",
            "设置 (Ctrl+,)",
            "प्राथमिकताएँ (Ctrl+,)",
            "Preferencias (Ctrl+,)",
            "Préférences (Ctrl+,)",
            "التفضيلات (Ctrl+,)",
            "পছন্দসমূহ (Ctrl+,)",
            "Настройки (Ctrl+,)",
            "Preferências (Ctrl+,)",
            "ترجیحات (Ctrl+,)",
        },
        ["browser.tip.about"] = new[]
        {
            "Informazioni su ManhwaReader (F1)",
            "About ManhwaReader (F1)",
            "关于 ManhwaReader (F1)",
            "ManhwaReader के बारे में (F1)",
            "Acerca de ManhwaReader (F1)",
            "À propos de ManhwaReader (F1)",
            "حول ManhwaReader (F1)",
            "ManhwaReader সম্পর্কে (F1)",
            "О ManhwaReader (F1)",
            "Sobre o ManhwaReader (F1)",
            "ManhwaReader کے بارے میں (F1)",
        },
        ["browser.tip.goto"] = new[]
        {
            "Vai alla tavola: scrivi il numero e premi Invio",
            "Go to page: type the number and press Enter",
            "跳转到页面：输入页码并按 Enter",
            "पृष्ठ पर जाएँ: संख्या लिखें और Enter दबाएँ",
            "Ir a la página: escribe el número y pulsa Intro",
            "Aller à la page : saisissez le numéro et appuyez sur Entrée",
            "الانتقال إلى الصفحة: اكتب الرقم واضغط Enter",
            "পৃষ্ঠায় যান: সংখ্যা লিখে Enter চাপুন",
            "Перейти к странице: введите номер и нажмите Enter",
            "Ir para a página: digite o número e pressione Enter",
            "صفحہ پر جائیں: نمبر لکھیں اور Enter دبائیں",
        },
        ["browser.status.folders"] = new[]
        {
            "Cartelle: {0}", "Folders: {0}", "文件夹：{0}", "फ़ोल्डर: {0}", "Carpetas: {0}",
            "Dossiers : {0}", "المجلدات: {0}", "ফোল্ডার: {0}", "Папки: {0}", "Pastas: {0}", "فولڈرز: {0}",
        },
        ["browser.status.archives"] = new[]
        {
            "Archivi: {0}", "Archives: {0}", "压缩包：{0}", "संग्रह: {0}", "Archivos: {0}",
            "Archives : {0}", "الأرشيفات: {0}", "আর্কাইভ: {0}", "Архивы: {0}", "Arquivos: {0}", "محفوظات: {0}",
        },
        ["browser.status.pages"] = new[]
        {
            "Tavole: {0}", "Pages: {0}", "页面：{0}", "पृष्ठ: {0}", "Páginas: {0}",
            "Pages : {0}", "الصفحات: {0}", "পৃষ্ঠা: {0}", "Страницы: {0}", "Páginas: {0}", "صفحات: {0}",
        },
        ["browser.status.units"] = new[]
        {
            "Unità: {0}", "Drives: {0}", "驱动器：{0}", "ड्राइव: {0}", "Unidades: {0}",
            "Lecteurs : {0}", "الأقراص: {0}", "ড্রাইভ: {0}", "Диски: {0}", "Unidades: {0}", "ڈرائیوز: {0}",
        },
        ["browser.status.denied"] = new[]
        {
            "Cartella non accessibile",
            "Folder not accessible",
            "无法访问文件夹",
            "फ़ोल्डर उपलब्ध नहीं है",
            "Carpeta no accesible",
            "Dossier inaccessible",
            "المجلد غير متاح",
            "ফোল্ডারটি অ্যাক্সেসযোগ্য নয়",
            "Папка недоступна",
            "Pasta inacessível",
            "فولڈر قابل رسائی نہیں",
        },
        ["browser.page.indicator"] = new[]
        {
            "Tavola {0} / {1}", "Page {0} / {1}", "第 {0} / {1} 页", "पृष्ठ {0} / {1}",
            "Página {0} / {1}", "Page {0} / {1}", "الصفحة {0} / {1}", "পৃষ্ঠা {0} / {1}",
            "Страница {0} / {1}", "Página {0} / {1}", "صفحہ {0} / {1}",
        },
        ["about.title"] = new[]
        {
            "Informazioni su ManhwaReader",
            "About ManhwaReader",
            "关于 ManhwaReader",
            "ManhwaReader के बारे में",
            "Acerca de ManhwaReader",
            "À propos de ManhwaReader",
            "حول ManhwaReader",
            "ManhwaReader সম্পর্কে",
            "О ManhwaReader",
            "Sobre o ManhwaReader",
            "ManhwaReader کے بارے میں",
        },
        ["about.version"] = new[]
        {
            "Versione {0}",
            "Version {0}",
            "版本 {0}",
            "संस्करण {0}",
            "Versión {0}",
            "Version {0}",
            "الإصدار {0}",
            "সংস্করণ {0}",
            "Версия {0}",
            "Versão {0}",
            "ورژن {0}",
        },
        ["about.close"] = new[]
        {
            "Chiudi",
            "Close",
            "关闭",
            "बंद करें",
            "Cerrar",
            "Fermer",
            "إغلاق",
            "বন্ধ করুন",
            "Закрыть",
            "Fechar",
            "بند کریں",
        },
        ["prefs.title"] = new[]
        {
            "Preferenze", "Preferences", "设置", "प्राथमिकताएँ", "Preferencias", "Préférences",
            "التفضيلات", "পছন্দসমূহ", "Настройки", "Preferências", "ترجیحات",
        },
        ["prefs.section.scroll"] = new[]
        {
            "Scorrimento", "Scrolling", "滚动", "स्क्रॉलिंग", "Desplazamiento", "Défilement",
            "التمرير", "স্ক্রলিং", "Прокрутка", "Rolagem", "اسکرولنگ",
        },
        ["prefs.arrow"] = new[]
        {
            "Freccia su / giù", "Up / down arrow", "上 / 下方向键", "ऊपर / नीचे तीर",
            "Flecha arriba / abajo", "Flèche haut / bas", "سهم أعلى / أسفل", "উপর / নিচ তীর",
            "Стрелка вверх / вниз", "Seta cima / baixo", "اوپر / نیچے تیر",
        },
        ["prefs.wheel"] = new[]
        {
            "Rotella del mouse", "Mouse wheel", "鼠标滚轮", "माउस व्हील", "Rueda del ratón",
            "Molette de la souris", "عجلة الفأرة", "মাউস হুইল", "Колесо мыши", "Roda do mouse", "ماؤس وہیل",
        },
        ["prefs.page"] = new[]
        {
            "Pagina su / giù", "Page up / down", "Page Up / Down 翻页键", "Page Up / Down",
            "Re Pág / Av Pág", "Page préc. / Page suiv.", "Page Up / Down", "Page Up / Down",
            "Page Up / Down", "Page Up / Down", "Page Up / Down",
        },
        ["prefs.smoothing"] = new[]
        {
            "Morbidezza", "Smoothing", "平滑", "स्मूदनेस", "Suavidad", "Fluidité", "السلاسة",
            "মসৃণতা", "Плавность", "Suavidade", "نرمی",
        },
        ["prefs.section.memory"] = new[]
        {
            "Memoria", "Memory", "内存", "मेमोरी", "Memoria", "Mémoire", "الذاكرة", "মেমরি",
            "Память", "Memória", "میموری",
        },
        ["prefs.cache"] = new[]
        {
            "Cache immagini", "Image cache", "图片缓存", "छवि कैश", "Caché de imágenes",
            "Cache d'images", "ذاكرة الصور المؤقتة", "ছবির ক্যাশে", "Кеш изображений",
            "Cache de imagens", "تصویروں کا کیشے",
        },
        ["prefs.section.appearance"] = new[]
        {
            "Aspetto", "Appearance", "外观", "रूप", "Apariencia", "Apparence", "المظهر",
            "চেহারা", "Внешний вид", "Aparência", "ظاہری شکل",
        },
        ["prefs.gap"] = new[]
        {
            "Spazio fra le tavole", "Gap between pages", "页面间距", "पृष्ठों के बीच अंतराल",
            "Espacio entre páginas", "Espace entre les pages", "المسافة بين الصفحات",
            "পৃষ্ঠার মধ্যে ফাঁক", "Промежуток между страницами", "Espaço entre páginas",
            "صفحات کے درمیان فاصلہ",
        },
        ["prefs.background"] = new[]
        {
            "Sfondo del lettore", "Reader background", "阅读器背景", "रीडर पृष्ठभूमि",
            "Fondo del lector", "Fond du lecteur", "خلفية القارئ", "রিডারের পটভূমি",
            "Фон читалки", "Fundo do leitor", "ریڈر کا پس منظر",
        },
        ["prefs.color.black"] = new[]
        {
            "Nero", "Black", "黑色", "काला", "Negro", "Noir", "أسود", "কালো", "Чёрный", "Preto", "سیاہ",
        },
        ["prefs.color.dark"] = new[]
        {
            "Scuro", "Dark", "深色", "गहरा", "Oscuro", "Sombre", "داكن", "গাঢ়", "Тёмный", "Escuro", "گہرا",
        },
        ["prefs.color.gray"] = new[]
        {
            "Grigio", "Gray", "灰色", "धूसर", "Gris", "Gris", "رمادي", "ধূসর", "Серый", "Cinza", "سرمئی",
        },
        ["prefs.color.white"] = new[]
        {
            "Bianco", "White", "白色", "सफ़ेद", "Blanco", "Blanc", "أبيض", "সাদা", "Белый", "Branco", "سفید",
        },
        ["prefs.color.sepia"] = new[]
        {
            "Seppia", "Sepia", "棕褐", "सेपिया", "Sepia", "Sépia", "بني داكن", "সেপিয়া", "Сепия", "Sépia", "سیپیا",
        },
        ["prefs.section.language"] = new[]
        {
            "Lingua", "Language", "语言", "भाषा", "Idioma", "Langue", "اللغة", "ভাষা", "Язык", "Idioma", "زبان",
        },
        ["prefs.section.startup"] = new[]
        {
            "Avvio", "Startup", "启动", "शुरुआत", "Inicio", "Démarrage", "بدء التشغيل", "শুরু",
            "Запуск", "Inicialização", "آغاز",
        },
        ["prefs.startFolder"] = new[]
        {
            "Cartella iniziale", "Start folder", "起始文件夹", "प्रारंभिक फ़ोल्डर", "Carpeta inicial",
            "Dossier de départ", "مجلد البدء", "শুরুর ফোল্ডার", "Начальная папка", "Pasta inicial",
            "ابتدائی فولڈر",
        },
        ["prefs.startFolder.hint"] = new[]
        {
            "Vuota = cartella utente. Un percorso passato da riga di comando ha la precedenza.",
            "Empty = user folder. A path passed on the command line takes precedence.",
            "留空 = 用户文件夹。命令行传入的路径优先。",
            "खाली = उपयोगकर्ता फ़ोल्डर। कमांड लाइन से दिया गया पथ प्राथमिकता लेता है।",
            "Vacía = carpeta del usuario. Una ruta pasada por línea de comandos tiene prioridad.",
            "Vide = dossier de l'utilisateur. Un chemin passé en ligne de commande est prioritaire.",
            "فارغ = مجلد المستخدم. المسار الممرر بسطر الأوامر له الأولوية.",
            "খালি = ব্যবহারকারীর ফোল্ডার। কমান্ড লাইনে দেওয়া পথ অগ্রাধিকার পায়।",
            "Пусто = папка пользователя. Путь из командной строки имеет приоритет.",
            "Vazio = pasta do usuário. Um caminho passado na linha de comando tem prioridade.",
            "خالی = صارف کا فولڈر۔ کمانڈ لائن سے دیا گیا راستہ ترجیح پاتا ہے۔",
        },
        ["prefs.settingsPath"] = new[]
        {
            "Impostazioni salvate in: {0}", "Settings saved in: {0}", "设置保存在：{0}",
            "सेटिंग सहेजी गई: {0}", "Ajustes guardados en: {0}", "Paramètres enregistrés dans : {0}",
            "تم حفظ الإعدادات في: {0}", "সেটিংস সংরক্ষিত: {0}", "Настройки сохранены в: {0}",
            "Configurações salvas em: {0}", "ترتیبات محفوظ: {0}",
        },
        ["prefs.reset"] = new[]
        {
            "Ripristina", "Reset", "重置", "रीसेट", "Restablecer", "Réinitialiser", "إعادة الضبط",
            "রিসেট", "Сбросить", "Redefinir", "ری سیٹ",
        },
        ["prefs.cancel"] = new[]
        {
            "Annulla", "Cancel", "取消", "रद्द करें", "Cancelar", "Annuler", "إلغاء", "বাতিল",
            "Отмена", "Cancelar", "منسوخ",
        },
        ["prefs.save"] = new[]
        {
            "Salva", "Save", "保存", "सहेजें", "Guardar", "Enregistrer", "حفظ", "সংরক্ষণ",
            "Сохранить", "Salvar", "محفوظ کریں",
        },
        ["prefs.browse"] = new[]
        {
            "Sfoglia…", "Browse…", "浏览…", "ब्राउज़…", "Examinar…", "Parcourir…", "استعراض…",
            "ব্রাউজ…", "Обзор…", "Procurar…", "براؤز…",
        },
        ["picker.title"] = new[]
        {
            "Scegli una cartella", "Choose a folder", "选择文件夹", "फ़ोल्डर चुनें", "Elegir una carpeta",
            "Choisir un dossier", "اختر مجلدًا", "ফোল্ডার বাছুন", "Выберите папку", "Escolher uma pasta",
            "فولڈر منتخب کریں",
        },
        ["picker.choose"] = new[]
        {
            "Seleziona", "Select", "选择", "चुनें", "Seleccionar", "Sélectionner", "اختيار",
            "নির্বাচন করুন", "Выбрать", "Selecionar", "منتخب کریں",
        },
        ["error.noImages"] = new[]
        {
            "Nessuna immagine .webp/.jpg/.png trovata in: {0}",
            "No .webp/.jpg/.png images found in: {0}",
            "未找到 .webp/.jpg/.png 图片：{0}",
            "में कोई .webp/.jpg/.png छवि नहीं मिली: {0}",
            "No se encontraron imágenes .webp/.jpg/.png en: {0}",
            "Aucune image .webp/.jpg/.png trouvée dans : {0}",
            "لم يتم العثور على صور .webp/.jpg/.png في: {0}",
            "কোনো .webp/.jpg/.png ছবি পাওয়া যায়নি: {0}",
            "Изображения .webp/.jpg/.png не найдены в: {0}",
            "Nenhuma imagem .webp/.jpg/.png encontrada em: {0}",
            "میں کوئی .webp/.jpg/.png تصویر نہیں ملی: {0}",
        },
        ["error.unsupported"] = new[]
        {
            "Formato non supportato: {0}", "Unsupported format: {0}", "不支持的格式：{0}",
            "असमर्थित प्रारूप: {0}", "Formato no compatible: {0}", "Format non pris en charge : {0}",
            "تنسيق غير مدعوم: {0}", "অসমর্থিত ফরম্যাট: {0}", "Неподдерживаемый формат: {0}",
            "Formato não suportado: {0}", "غیر تعاون یافتہ فارمیٹ: {0}",
        },
        ["error.notFound"] = new[]
        {
            "Percorso inesistente: {0}", "Path not found: {0}", "路径不存在：{0}", "पथ नहीं मिला: {0}",
            "Ruta inexistente: {0}", "Chemin introuvable : {0}", "المسار غير موجود: {0}",
            "পথ পাওয়া যায়নি: {0}", "Путь не найден: {0}", "Caminho não encontrado: {0}",
            "راستہ موجود نہیں: {0}",
        },
        ["error.archiveTool"] = new[]
        {
            "Per aprire gli archivi RAR/TAR compressi serve 7-Zip (7z.exe) oppure tar. Installa 7-Zip e riprova.",
            "To open compressed RAR/TAR archives you need 7-Zip (7z.exe) or tar. Install 7-Zip and try again.",
            "打开压缩的 RAR/TAR 压缩包需要 7-Zip（7z.exe）或 tar。请安装 7-Zip 后重试。",
            "संपीड़ित RAR/TAR संग्रह खोलने के लिए 7-Zip (7z.exe) या tar चाहिए। 7-Zip इंस्टॉल करके फिर प्रयास करें।",
            "Para abrir archivos RAR/TAR comprimidos se necesita 7-Zip (7z.exe) o tar. Instala 7-Zip y vuelve a intentarlo.",
            "Pour ouvrir les archives RAR/TAR compressées, il faut 7-Zip (7z.exe) ou tar. Installez 7-Zip et réessayez.",
            "لفتح أرشيفات RAR/TAR المضغوطة تحتاج إلى 7-Zip (7z.exe) أو tar. ثبّت 7-Zip وأعد المحاولة.",
            "সংকুচিত RAR/TAR আর্কাইভ খুলতে 7-Zip (7z.exe) বা tar দরকার। 7-Zip ইনস্টল করে আবার চেষ্টা করুন।",
            "Для сжатых архивов RAR/TAR нужен 7-Zip (7z.exe) или tar. Установите 7-Zip и повторите попытку.",
            "Para abrir arquivos RAR/TAR compactados é necessário 7-Zip (7z.exe) ou tar. Instale o 7-Zip e tente novamente.",
            "کمپریسڈ RAR/TAR آرکائیوز کھولنے کے لیے 7-Zip (7z.exe) یا tar درکار ہے۔ 7-Zip انسٹال کریں اور دوبارہ کوشش کریں۔",
        },
        ["error.extractFailed"] = new[]
        {
            "Estrazione dell'archivio non riuscita.",
            "Could not extract the archive.",
            "无法解压压缩包。",
            "संग्रह निकाला नहीं जा सका।",
            "No se pudo extraer el archivo.",
            "Impossible d'extraire l'archive.",
            "تعذر استخراج الأرشيف.",
            "আর্কাইভটি এক্সট্র্যাক্ট করা যায়নি।",
            "Не удалось распаковать архив.",
            "Não foi possível extrair o arquivo.",
            "آرکائیو نکالا نہیں جا سکا۔",
        },
        ["error.extractTimeout"] = new[]
        {
            "Estrazione troppo lunga con {0}.", "Extraction took too long with {0}.", "使用 {0} 解压超时。",
            "{0} से निकालने में बहुत अधिक समय लगा।", "La extracción con {0} tardó demasiado.",
            "Extraction trop longue avec {0}.", "استغرق الاستخراج وقتًا طويلًا مع {0}.",
            "{0} দিয়ে এক্সট্র্যাক্ট করতে অনেক সময় লেগেছে।", "Распаковка с {0} заняла слишком много времени.",
            "A extração com {0} demorou demais.", "{0} کے ساتھ نکالنے میں بہت وقت لگا۔",
        },
        ["error.startFailed"] = new[]
        {
            "Impossibile avviare {0}.", "Could not start {0}.", "无法启动 {0}。", "{0} शुरू नहीं किया जा सका।",
            "No se pudo iniciar {0}.", "Impossible de démarrer {0}.", "تعذر تشغيل {0}.",
            "{0} চালু করা যায়নি।", "Не удалось запустить {0}.", "Não foi possível iniciar {0}.",
            "{0} شروع نہیں کیا جا سکا۔",
        },
        ["error.settingsSave"] = new[]
        {
            "Non è stato possibile salvare le preferenze:\n{0}",
            "Could not save the preferences:\n{0}",
            "无法保存设置：\n{0}",
            "प्राथमिकताएँ सहेजी नहीं जा सकीं:\n{0}",
            "No se pudieron guardar las preferencias:\n{0}",
            "Impossible d'enregistrer les préférences :\n{0}",
            "تعذر حفظ التفضيلات:\n{0}",
            "পছন্দসমূহ সংরক্ষণ করা যায়নি:\n{0}",
            "Не удалось сохранить настройки:\n{0}",
            "Não foi possível salvar as preferências:\n{0}",
            "ترجیحات محفوظ نہیں کی جا سکیں:\n{0}",
        },
        ["window.title"] = new[]
        {
            "{0} — ManhwaReader ({1} tavole)",
            "{0} — ManhwaReader ({1} pages)",
            "{0} — ManhwaReader（{1} 页）",
            "{0} — ManhwaReader ({1} पृष्ठ)",
            "{0} — ManhwaReader ({1} páginas)",
            "{0} — ManhwaReader ({1} pages)",
            "{0} — ManhwaReader ({1} صفحة)",
            "{0} — ManhwaReader ({1} পৃষ্ঠা)",
            "{0} — ManhwaReader ({1} страниц)",
            "{0} — ManhwaReader ({1} páginas)",
            "{0} — ManhwaReader ({1} صفحات)",
        },
    };
}
