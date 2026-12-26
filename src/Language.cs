using System;
using System.Collections.Generic;
using System.Windows;
using Microsoft.Win32;

internal static class L {
 internal static bool English;
 internal static FlowDirection Direction {get{return English?FlowDirection.LeftToRight:FlowDirection.RightToLeft;}}
 internal static MessageBoxOptions Options {get{return English?MessageBoxOptions.None:MessageBoxOptions.RtlReading|MessageBoxOptions.RightAlign;}}
 static readonly Dictionary<string,string> Pairs=new Dictionary<string,string>(StringComparer.Ordinal){
  {"ذخیرهٔ تنظیمات ظاهری ممکن نشد.","Could not save appearance settings."},
  {"آی‌پی محلی","Local IP"},
  {"محلی • ","Local • "},
  {"مسیر خروجی","Outbound route"},
  {"مسیر • ","Route • "},
  {"مجازی • ","Virtual • "},
  {"مسیر انتخابی ویندوز برای 1.1.1.1\n","Windows route to 1.1.1.1\n"},
  {"نامشخص","Unknown"},
  {"یک نسخه از سپهر در حال اجراست.","Sepehr is already running."},
  {"اجرای سپهر ممکن نشد.\n","Sepehr could not start.\n"},
  {"  |  دیوارهٔ آتش شخصی","  |  Personal Firewall"},
  {"مسیر نصب در ویندوز ثبت نشده است. فایل اجرایی را انتخاب کنید.","Windows has no installation path for this app. Select its executable."},
  {" • پوشهٔ اختصاصی برنامه را انتخاب کنید"," • Select the app's own folder"},
  {"ردیف جدید ابتدا آزاد است. پس از بررسی جزئیات، «قطع» را بزنید. قوانین برای ورود و خروج در تمام نمایه‌ها باقی می‌مانند. پیش از قطع، برنامهٔ هدف را کاملاً ببندید و بعد از تأیید قوانین دوباره اجرا کنید.\n\nدر «تنظیمات» فاصلهٔ پایش و آیکون ردیف را تغییر دهید. برای راهنمای رفع «بررسی ناقص» روی ردیف کلیک کنید. تغییرات پوشه جداگانه پایش می‌شوند. فایل جدید ممکن است پیش از پایش متصل شود. برای افزودن مسیرهای بیرونی «حالت پیشرفته» و برای جداسازی شبکه «اجرای ایزوله» را انتخاب کنید. اجرای ایزوله فقط نسخهٔ داخل محیط موقت را پوشش می‌دهد. «ثبت محلی» یعنی مشخصات قوانین محلی خوانده شده است و تضمین قطع تمام ترافیک نیست.\n\nبرای منع فرزند از همهٔ میان‌برها، حفاظت خودکار را در حالت پیشرفته ذخیره کنید و پیش از اجرای مجدد تطبیق را بزنید. برای محفظهٔ جداگانه، یک ردیف مسدود را انتخاب و «اجرای سخت‌گیرانه» را بزنید. در حالت پیشرفته می‌توانید برای دسکتاپ یا آغاز ویندوز میان‌بر محفظه بسازید. اجرای مستقیم و میان‌برهای عادی محفظه ندارند.\n\nبرای پاک‌سازی قوانین، رفع قطع همه را بزنید و نتیجه را بررسی کنید. برای حذف اطلاعات فهرست، همهٔ ردیف‌ها را انتخاب و حذف کنید.","New entries start unblocked. Close the app completely, check its details and select Block selected. Check the rules before reopening it. Inbound and outbound rules remain in effect across all profiles.\n\nUse Settings to change monitoring intervals and the selected icon. Click an Incomplete row for help. Folder changes are monitored separately. New files may connect before detection. Use Advanced to add files outside the main folder. Run in Sandbox isolates only the temporary copy. Local rules means Sepehr read the local rule settings. It does not guarantee that all traffic is blocked.\n\nTo prevent direct child processes on launch, save automatic protection in Advanced and verify the rules before reopening the app. For a dedicated container, select one blocked entry and choose Strict launch. Advanced can create container shortcuts for the desktop or sign-in. Regular shortcuts and direct launches do not use the container.\n\nTo remove Sepehr rules, choose Unblock all and verify the result. To clear the list, select every entry and choose Remove."},
  {"برای دریافت آی‌پی عمومی و موقعیت تقریبی، هر پنج دقیقه در این نشست به ipinfo.io درخواست ارسال شود؟ سرویس آی‌پی خروجی شما را می‌بیند. برای توقف دوباره همین دکمه را بزنید.","Request your public IP and approximate location from ipinfo.io every five minutes during this session? The service will see your outgoing IP address. Click the same button again to stop."},
  {"قوانین قبلی باقی می‌مانند. با بستن سپهر، شناسایی فایل‌های جدید متوقف می‌شود. خارج می‌شوید؟","Existing rules will remain active. Sepehr will stop detecting new files when you close it. Exit now?"},
  {" • انتخاب فایل"," • Choose a file"},
  {"فایل اجرایی|*.exe;*.com;*.scr","Executables|*.exe;*.com;*.scr"},
  {"پوشه و تمام زیرپوشه‌های این فایل هم بررسی شوند؟\nبله برای پوشهٔ اختصاصی برنامه و خیر برای همین فایل\n\n","Include this file's folder and all subfolders?\nChoose Yes for a dedicated app folder or No for this file only.\n\n"},
  {"  |  برنامه‌های نصب‌شده و در حال اجرا","  |  Installed and running apps"},
  {"نام برنامه یا بخشی از مسیر را بنویسید","Enter an app name or part of its path"},
  {"انتخاب برنامه","Select app"},
  {"این مسیر در فهرست هست.","This path is already listed."},
  {"در حال بررسی مسیرها…","Checking paths…"},
  {" فایل اجرایی شناسایی شد. "," executable(s) found. "},
  {"\nبه فهرست اضافه شود؟ هنوز محدودیتی اعمال نمی‌شود.","\nAdd to the list? No restrictions will be applied yet."},
  {"افزودن لغو شد.","Addition canceled."},
  {"ابتدا یک ردیف را انتخاب کنید.","Select an entry first."},
  {"آخرین اجرای سخت‌گیرانه در این نشست • شناسهٔ فرایند ","Last strict launch in this session • Process ID "},
  {" (ممکن است بسته شده باشد)\r\n"," (may have exited)\r\n"},
  {"حفاظت خودکار • منع فرزند مستقیم در اجرای بعدی مسیرهای ثبت‌شدهٔ مسدود\r\n","Automatic protection • Prevents direct child processes the next time a registered blocked path runs.\r\n"},
  {"فرزند بدون قانون سپهر    ","Child without a Sepehr rule    "},
  {"پوشهٔ همراه    ","Companion folder    "},
  {"سرویس    ","Service    "},
  {"[قطع به درخواست ","[Blocked by "},
  {"[بدون درخواست سپهر]  ","[No Sepehr block]  "},
  {"ردیفی انتخاب نشده است.","No entries selected."},
  {"اجرای بعدی مسیرهای خودکار، از جمله میان‌بر و آغاز ویندوز، اجازهٔ ایجاد فرزند مستقیم نخواهد داشت. برنامه‌های چندفرایندی ممکن است کار نکنند. ابتدا همهٔ نمونه‌ها را ببندید.\n","Automatic protection will prevent direct child processes on subsequent launches, including shortcuts and sign-in. Apps that use multiple processes may stop working. Close all instances first.\n"},
  {"حذف ردیف‌ها و رفع محدودیت اختصاصی آن‌ها","Remove entries and their individual restrictions"},
  {"قطع ورودی و خروجی اینترنت و شبکهٔ محلی","Block inbound and outbound Internet and local network access"},
  {"رفع قوانین اختصاصی سپهر","Remove Sepehr rules"},
  {" ردیف و "," entries and "},
  {" فایل شناسایی‌شده\n"," detected files\n"},
  {"ابتدا برنامه‌های هدف را ببندید. فایل‌های جدید پوشه هم مشمول می‌شوند.","Close the selected apps first. New files in monitored folders will be included after detection."},
  {"قوانین مشترک و سایر سیاست‌های ویندوز باقی می‌مانند. رفع قطع، دسترسی به اینترنت را تضمین نمی‌کند.","Shared rules and other Windows policies remain active. Removing Sepehr rules does not guarantee Internet access."},
  {"\nادامه می‌دهید؟","\nContinue?"},
  {"ثبت محلی","Local rules"},
  {"قطع و منع فرزند","Block + no children"},
  {"بدون قانون سپهر","No Sepehr rule"},
  {" ردیف     •     "," entries     •     "},
  {" درخواست قطع     •     "," blocks requested     •     "},
  {" فایل یکتا"," unique files"},
  {"در حال تطبیق قوانین با دیوارهٔ آتش ویندوز…","Checking rules against Windows Firewall…"},
  {"سرویس دیوارهٔ آتش اجرا نیست.","The Windows Firewall service is not running."},
  {"پایش فوری بعضی پوشه‌ها فعال نیست. بازبینی دوره‌ای ادامه دارد.","Some folders cannot be watched in real time. Periodic checks will continue."},
  {"تأیید نشد","Unverified"},
  {"تطبیق محلی انجام شد. پایش پوشه‌ها و بازبینی دوره‌ای فعال است.","Local rules checked. Folder monitoring and periodic checks are active."},
  {"●  متصل","●  Online"},
  {"○  بدون اینترنت","○  Offline"},
  {"توقف دریافت موقعیت","Stop location lookup"},
  {"نمایش موقعیت","Show location"},
  {"غیرفعال","Disabled"},
  {"در حال دریافت…","Looking up…"},
  {"برای توقف دریافت کلیک کنید","Click to stop location requests"},
  {"نامشخص • توقف","Unknown • Stop"},
  {"نمونه","Sample"},
  {"محلی • وای‌فای","Local • Wi-Fi"},
  {"مجازی • تونل","Virtual • Tunnel"},
  {"تهران، ایران","Tehran, Iran"},
  {"پیش‌نمایش با داده‌های نمونه   •   پایش تغییرات پوشه و بازبینی دوره‌ای","Sample data   •   Folder monitoring and periodic checks"},
  {"تنظیم قبلی ویندوز برای این نام وجود دارد.","Windows already has a policy for this name."},
  {"تنظیم هم‌زمان تغییر کرد.","Settings changed during this operation."},
  {"چند تنظیم برای مسیر وجود دارد.","Multiple policies exist for this path."},
  {"سیاست ویندوز تغییر کرده و برای حفظ تنظیمات شما حذف نشد.","The Windows policy was modified. Sepehr left it in place to protect your settings."},
  {"سیاست در حال تغییر است.","The policy is being changed."},
  {"رفع منع فرزند تأیید نشد.","Removal of the child process restriction could not be verified."},
  {"ثبت مالکیت سیاست معتبر نیست.","Invalid policy ownership record."},
  {"سیاست قبلی هنوز ثبت است.","An earlier policy is still registered."},
  {"سیاست قبلی یا تغییر یافته است. بازنویسی نشد.","A pre-existing or modified policy was left unchanged."},
  {"منع ایجاد فرزند تأیید نشد.","The child process restriction could not be verified."},
  {"پاسخ ویندوز دیر رسید.","Windows took too long to respond."},
  {"ثبت سیاست ویندوز تأیید نشد.","Windows did not confirm the policy."},
  {"تنظیم جدید قابل شناسایی نیست.","The new setting could not be identified."},
  {" • حفاظت خودکار فقط برای فایل اجرایی با پسوند exe پشتیبانی می‌شود."," • Automatic protection supports .exe files only."},
  {"خودکار","Automatic"},
  {"عادی","Standard"},
  {"پیشرفته","Advanced"},
  {"پوشه و زیرپوشه‌ها","Folder tree"},
  {"فایل","File"},
  {"مسیر باید روی دیسک محلی و خارج از ریشه باشد.","Choose a path on a local fixed drive outside the drive root."},
  {"مسیر ویندوز یا خود سپهر قابل انتخاب نیست.","Windows and Sepehr paths cannot be selected."},
  {"فقط فایل اجرایی پشتیبانی می‌شود.","Only executable files are supported."},
  {"یک زیرپوشهٔ اختصاصی برنامه را انتخاب کنید.","Choose a dedicated subfolder for this app."},
  {"پیوند یا مسیر ارجاعی باید از مسیر واقعی اضافه شود.","Use the actual path instead of a link or reparse point."},
  {"شناسهٔ سرویس نامعتبر است.","Invalid service ID."},
  {"سرویس در دسترس نیست.","Service unavailable."},
  {"مسیر اجرایی سرویس تشخیص داده نشد.","The service executable could not be identified."},
  {"مسیر همراه قابل بررسی نیست. ","Cannot check companion path. "},
  {"فایل پیدا نشد.","File not found."},
  {"پوشه بسیار بزرگ است. محدوده را کوچک کنید.","Folder too large. Choose a smaller folder."},
  {" مسیر خوانده نشد یا پیوند بود."," paths were unreadable or links."},
  {"بیش از هزار فایل، پوشهٔ کوچک‌تری انتخاب کنید.","Over 1,000 files found. Choose a smaller folder."},
  {"فایل اجرایی یافت نشد.","No executable files found."},
  {"  •  در حال اجرا","  •  Running"},
  {"دیوارهٔ آتش خاموش است یا سیاست ویندوز محدودیت دارد.","The firewall is off or a Windows policy restricts changes."},
  {"قوانین هم‌نام یافت شدند. تطبیق مؤثر را بررسی کنید.","Duplicate rule names found. Check the effective policy."},
  {"مشخصات قانون با درخواست یکسان نیست.","Rule settings differ from the request."},
  {"حذف برخی قوانین تأیید نشد.","Removal of some rules could not be verified."},
  {"پیش‌نمایش","Preview"},
  {"بررسی ناقص","Incomplete"},
  {"هم‌پوشانی","Shared rule"},
  {"برخی مسیرها کامل بررسی نشدند. جزئیات ردیف را ببینید.","Some paths could not be fully checked. See entry details."},
  {"اجرا در محیط جدا متوقف شد. فایل را روی سیستم اصلی اجرا نکنید.","Sandbox launch stopped. Do not run this file on the host."},
  {"زمان‌بندی • ","Scheduled • "},
  {"برخی وظایف خوانده نشدند.","Some tasks could not be read."},
  {"زمان‌بندی ناقص است.","Task list incomplete."},
  {"همراه ناشناخته","Unknown companion"},
  {" مسیر فرزند بدون قانون سپهر دیده شد. ردیف‌های هشدار را در حالت پیشرفته بررسی کنید."," child paths have no Sepehr rules. Review the flagged entries in Advanced."},
  {"فهرست فرایندهای فرزند در دسترس نیست. قوانین فایل‌ها جداگانه بررسی شده‌اند.","Child process list unavailable. File rules were checked separately."},
  {"پوشهٔ همراه","Folder attachment"},
  {"سرویس • ","Service • "},
  {" • انتخاب فعلی"," • Currently selected"},
  {"پیوست فعلی","Current attachment"},
  {"فرایند • نیازمند بررسی","Process • Review needed"},
  {"فرایند فرزند احتمالی","Process • Possible child"},
  {"فهرست فرایندها ناقص است.","Process list incomplete."},
  {"برخی سرویس‌ها خوانده نشدند.","Some services could not be read."},
  {"فهرست سرویس‌ها ناقص است.","Service list incomplete."},
  {"آغاز ویندوز • ","Startup • "},
  {"برخی موارد آغازین خوانده نشدند.","Some startup items could not be read."},
  {"دسترسی به زمان‌بندی ممکن نشد.","Task Scheduler is unavailable."},
  {"ابتدا یک ردیف را برای مدیریت فایل‌های همراه انتخاب کنید.","Select one entry to manage its companion files."},
  {"  |  حالت پیشرفته • ","  |  Advanced • "},
  {"با کادر زیر نام یا مسیر را جست‌وجو کنید و فقط موارد مرتبط را علامت بزنید. انتخاب سرویس، مسیر کنونی و تغییرات بعدی فایل آن را پوشش می‌دهد. همهٔ استفاده‌کنندگان فایل مشترک محدود می‌شوند. برای جداکردن پیوست، ابتدا رفع قطع کنید. ","Search by name or path and select only related items. Selecting a service covers its current executable and future path changes. Everyone using a shared file will be affected. Unblock the entry before removing attachments. "},
  {"حفاظت خودکار هنگام قطع • منع ساخت فرزند مستقیم برای مسیرهای اجرایی از میان‌بر، آغاز ویندوز و اجرای مستقیم","Automatic protection • Prevent direct child processes on launch, including shortcuts and sign-in"},
  {"جست‌وجو در نام سرویس یا مسیر","Search by service name or path"},
  {"فرایند","Process"},
  {"انتخاب‌ها","Selected"},
  {" مورد  •  "," items  •  "},
  {" انتخاب"," selected"},
  {"همه","All"},
  {"سرویس","Service"},
  {"زمان‌بندی","Scheduled"},
  {"آغاز ویندوز","Startup"},
  {"پوشه","Folder"},
  {" • پوشهٔ اختصاصی همراه را انتخاب کنید"," • Choose a dedicated companion folder"},
  {"این پوشه از قبل محدودهٔ اصلی است.","This folder is already the main folder."},
  {"افزودن فایل دیگر","Add another file"},
  {" • فایل‌های همراه"," • Companion files"},
  {"انتخاب دستی","Manual selection"},
  {"ذخیرهٔ تنظیمات","Save settings"},
  {"اجرای سخت‌گیرانه","Strict launch"},
  {"پس از ذخیرهٔ پیوست‌ها و قطع ردیف استفاده کنید","Save attachments and block this entry first"},
  {"ابتدا تغییرات پیوست‌ها را ذخیره کنید.","Save attachment changes first."},
  {"محفظه در آغاز ویندوز","Container at sign-in"},
  {"میان‌بر محفظه روی دسکتاپ","Desktop container shortcut"},
  {"ابتدا تنظیمات را ذخیره کنید.","Save settings first."},
  {"پس از ذخیره و قطع فعال می‌شود. میان‌بر عادی محفظه ندارد.","Save and block to enable. Regular shortcuts do not use the container."},
  {"برای تمام مسیرهای اجرایی این ردیف، منع ساخت فرزند در اجراهای بعدی فعال می‌شود. برنامه‌های چندفرایندی ممکن است کار نکنند.","Subsequent launches of all executables in this entry will block child processes. Apps that rely on multiple processes may stop working."},
  {"منع فرزند این ردیف برداشته می‌شود و قوانین شبکه باقی می‌مانند.","The child process restriction will be removed for this entry. Network rules will remain."},
  {"\nاین تغییر برای همهٔ کاربران ویندوز است. ادامه می‌دهید؟\n","\nThis affects all Windows users. Continue?\n"},
  {"محیط ایزولهٔ ویندوز در دسترس نیست. اگر آن را تازه فعال کرده‌اید ابتدا در فرصت مناسب رایانه را راه‌اندازی مجدد کنید. هیچ فایلی روی میزبان اجرا نمی‌شود.\nپنجرهٔ قابلیت‌های اختیاری ویندوز باز شود؟","Windows Sandbox is unavailable. If you just enabled it, restart the computer when convenient. No file will run on the host.\nOpen Windows Features?"},
  {" • انتخاب فایل اجرایی یا نصب‌کننده از پوشهٔ اختصاصی"," • Choose an executable or installer in a dedicated folder"},
  {"برنامهٔ ویندوز|*.exe","Windows app|*.exe"},
  {"فقط نسخهٔ موقت در محیط جدا اجرا می‌شود. اتصال شبکه و تبادل کلیپ‌بورد غیرفعال است. نسخه و سرویس‌های از قبل نصب‌شدهٔ میزبان تغییری نمی‌کنند.\n\nتمام این پوشه و زیرپوشه‌ها برای مهمان خواندنی و در آن کپی می‌شوند. پوشه باید اختصاصی و بدون دادهٔ خصوصی باشد.\n","Only a temporary copy will run in Windows Sandbox. Networking and clipboard sharing are disabled. Installed apps and services on the host will remain unchanged.\n\nThe guest can read this entire folder and its subfolders and will copy them. Choose a dedicated folder with no private data.\n"},
  {"\n\nفایل انتخابی\n","\n\nSelected file\n"},
  {"\n\nبا بستن محیط، تغییرات پاک می‌شوند. برای برنامه‌های وابسته به نصب، نصب‌کننده را انتخاب کنید. ادامه می‌دهید؟","\n\nClosing the sandbox discards changes. For apps requiring installation, choose the installer. Continue?"},
  {"اعتبارسنجی تنظیمات اجرا ناموفق بود.","Launch configuration validation failed."},
  {"درخواست اجرای جدا به ویندوز ارسال شد. فقط در پنجرهٔ محیط ایزوله ادامه دهید.","Sandbox launch requested. Continue only inside Windows Sandbox."},
  {"محیط جدا راه‌اندازی نشد. برنامه روی میزبان اجرا نشد.\n","The sandbox could not start. The app did not run on the host.\n"},
  {"میان‌بر معتبر نیست.","Invalid shortcut."},
  {"ردیف مسدود با حفاظت خودکار پیدا نشد. تنظیمات و میان‌بر را بررسی کنید.","No matching blocked entry with automatic protection. Check your settings and shortcut."},
  {"اجرای دیگری در حال بررسی است.","Another launch is being checked."},
  {"همراه ناشناخته را در سپهر بررسی کنید.","Review the unknown companion in Sepehr."},
  {"فهرست فایل‌ها تغییر کرده است. در سپهر بازبینی کنید.","The file list changed. Refresh it in Sepehr."},
  {"اجرای محفظه متوقف شد. اجرای عادی انجام نشد.\n","Container launch stopped. No normal launch was attempted.\n"},
  {"این میان‌بر از قبل وجود دارد. برای جایگزینی، ابتدا میان‌بر پیشین را حذف کنید.","This shortcut already exists. Delete the previous shortcut before replacing it."},
  {" • محفظهٔ اختصاصی"," • Dedicated container"},
  {"ذخیرهٔ میان‌بر تأیید نشد.","Could not verify the saved shortcut."},
  {" • فایل اصلی"," • Main executable"},
  {"برنامه|*.exe","App|*.exe"},
  {"فایل اصلی مسدود و بدون هشدار را انتخاب کنید.","Select a blocked main executable with no warnings."},
  {"پوشهٔ میان‌بر در دسترس نیست.","The shortcut folder is unavailable."},
  {"سپهر - ","Sepehr - "},
  {"هنگام ورود به این حساب، ویندوز این برنامه را از میان‌بر محفظه باز کند؟ ابتدا اجرای عادی آن را در آغاز ویندوز غیرفعال کنید.","Launch this app in its container when you sign in? Disable its regular startup entry first."},
  {"میان‌بر محفظه روی دسکتاپ ساخته شود؟","Create a desktop shortcut for this container?"},
  {"\nفقط این میان‌بر از محفظه استفاده می‌کند. میان‌برهای قبلی تغییر نمی‌کنند. برای لغو، فایل زیر را حذف کنید.\n","\nOnly this shortcut uses the container. Existing shortcuts stay unchanged. To undo this, delete the following file.\n"},
  {"میان‌بر ساخته شد. پس از تغییر نسخه یا جابه‌جایی سپهر آن را دوباره بسازید.\n","Shortcut created. Recreate it after updating or moving Sepehr.\n"},
  {"سپهر  |  دیوارهٔ آتش شخصی","Sepehr  |  Personal Firewall"},
  {"سپهر","Sepehr"},
  {"دیوارهٔ آتش شخصی","Personal Firewall"},
  {"وضعیت اینترنت","Internet"},
  {"آی‌پی عمومی","Public IP"},
  {"موقعیت تقریبی","Approximate location"},
  {"＋   برنامه‌های نصب‌شده","＋   Installed apps"},
  {"افزودن پوشه","Add folder"},
  {"افزودن فایل","Add file"},
  {"فهرست برنامه‌ها","Applications"},
  {"اجرای ایزوله","Run in Sandbox"},
  {"تطبیق با ویندوز","Verify rules"},
  {"حالت پیشرفته","Advanced"},
  {"فقط برای یک ردیف مسدود • بدون مجوز شبکه و با منع فرزند مستقیم","Select one blocked entry • No network capabilities or direct child processes"},
  {"حفاظت خودکار در حالت پیشرفته","Automatic protection in Advanced"},
  {"برای محفظهٔ اختصاصی از میان‌بر سپهر یا اجرای سخت‌گیرانه استفاده کنید.","Use Strict launch or a Sepehr shortcut for a dedicated container."},
  {"نام برنامه","Application"},
  {"حالت","Mode"},
  {"محدوده","Scope"},
  {"فایل‌ها","Files"},
  {"مسیر","Path"},
  {"وضعیت","Status"},
  {"هنوز برنامه‌ای اضافه نکرده‌اید","No apps added yet"},
  {"از بالای صفحه نام برنامه را جست‌وجو کنید یا پوشه و فایل آن را انتخاب کنید.","Search installed apps above or choose a file or folder."},
  {"برای رفع «بررسی ناقص» روی ردیف کلیک کنید. برای انتخاب چند ردیف، کلید کنترل را نگه دارید.","Click an Incomplete row for help. Hold Ctrl to select multiple entries."},
  {"قطع انتخاب‌ها","Block selected"},
  {"رفع قطع انتخاب‌ها","Unblock selected"},
  {"قطع کل فهرست","Block all"},
  {"رفع قطع همه","Unblock all"},
  {"جزئیات","Details"},
  {"حذف","Remove"},
  {"بازبینی","Refresh"},
  {"راهنما","Help"},
  {"پوسته‌ • تاریک","Theme • Dark"},
  {"تغییر پوسته میان تاریک، روشن و سیستم","Switch between dark, light and system themes"},
  {"مهلت خواندن قوانین مؤثر تمام شد.","Reading the effective policy timed out."},
  {"خواندن قوانین مؤثر ویندوز ممکن نشد. وضعیت تأیید نشده است.","Could not read the effective Windows rules. Status unverified."},
  {"پاسخ ویندوز ناقص است.","Incomplete response from Windows."},
  {"یک نمایه خاموش است یا اجازهٔ اعمال قواعد محلی ندارد.","A profile is off or does not allow local rules."},
  {"ورودی","Inbound"},
  {"خروجی","Outbound"},
  {" تأیید نشد    "," unverified    "},
  {"قانون اضافی    ","Extra rule    "},
  {"در حال خواندن سیاست مؤثر ویندوز و مقایسهٔ هر دو جهت…","Reading the effective Windows policy and checking both directions…"},
  {"بررسی کامل نشد.","Check incomplete."},
  {" • فرزند بدون قانون سپهر مشاهده شده است."," • A child process has no Sepehr rule."},
  {"سپهر قانون مسدودسازی فعالی ندارد.","Sepehr has no active blocking rules."},
  {"قوانین ورودی و خروجی با سیاست مؤثر ویندوز تطبیق دارند.","Inbound and outbound rules match the effective Windows policy."},
  {"تطبیق کامل نیست. موارد نیازمند بررسی را ببینید.","Some checks failed. Review the listed items."},
  {"\n\nمسیرهای درخواستی برای قطع    ","\n\nPaths requested for blocking    "},
  {"\nقوانین مورد انتظار    ","\nExpected rules    "},
  {"\nقوانین سپهر در سیاست مؤثر    ","\nEffective Sepehr rules    "},
  {"\nنمایه‌های دارای سیاست پیش‌فرض قطع خروجی    ","\nProfiles that block outbound traffic by default    "},
  {" از ۳\n\nرفع قطع فقط قوانین سپهر را برمی‌دارد. این بررسی لحظه‌ای است و اتصال واقعی همهٔ برنامه‌ها را آزمایش نمی‌کند.\n\n"," of 3\n\nUnblocking removes only Sepehr rules. This is a snapshot. It does not test each app's actual connection.\n\n"},
  {"تطبیق تأیید نشد.","Verification failed."},
  {" • کد ویندوز "," • Windows error "},
  {"سپهر • اجرای محدود","Sepehr • Restricted launch"},
  {"ساخت شناسهٔ محدود ممکن نشد. ","Could not create a restricted identity. "},
  {"خواندن شناسهٔ امنیتی ممکن نشد","Could not read the security token"},
  {"خواندن محدودیت‌ها ممکن نشد","Could not read restrictions"},
  {"محفظهٔ برنامه فعال نیست.","AppContainer is inactive."},
  {"مجوز اضافی در محفظه وجود دارد.","The container has extra capabilities."},
  {"شناسهٔ محفظه مطابق انتظار نیست.","Unexpected container identity."},
  {"بررسی سیاست ایجاد فرزند ممکن نشد","Could not check the child process policy"},
  {"سیاست منع فرزند تأیید نشد.","The child process policy could not be verified."},
  {"فایل اجرایی در دسترس نیست.","Executable unavailable."},
  {"ویندوز از این روش پشتیبانی نمی‌کند.","This version of Windows does not support this method."},
  {"ایجاد فهرست محدودیت‌ها ممکن نشد","Could not create the restriction list"},
  {"تنظیم محفظه ممکن نشد","Could not configure the container"},
  {"تنظیم منع ایجاد فرزند ممکن نشد","Could not restrict child processes"},
  {"ویندوز اجرای محدود را نپذیرفت","Windows rejected the restricted launch"},
  {"شروع کنترل‌شده ممکن نشد.","Controlled startup failed."},
  {"وضعیت فرایند تأیید نشد.","Could not verify process status."},
  {"خروجی برنامه خوانده نشد","Could not read the exit code"},
  {"برنامه در محیط محدود بلافاصله بسته شد. کد خروج ","The app exited immediately in the container. Exit code "},
  {"پاسخ آزمون دریافت نشد.","No test response received."},
  {"فایل در محدودهٔ مسدود این ردیف نیست.","This file is outside the blocked scope of this entry."},
  {"ابتدا هشدارهای ردیف و فرایندهای همراه را بررسی کنید.","Review entry warnings and companion processes first."},
  {"سیاست مؤثر ویندوز تأیید نشد.\n","Effective Windows policy not verified.\n"},
  {"ابتدا برنامه و همراهانش را ببندید، ردیف را مسدود کنید و فقط همان ردیف را انتخاب کنید.","Close the app and its companions, block its entry and select only that entry."},
  {" • فایل اصلی در پوشهٔ مسدود"," • Main executable in the blocked folder"},
  {"فقط فایل اجرایی اصلی یا فایلی داخل پوشهٔ اصلی همین ردیف مجاز است.","Select the main executable or a file inside this entry's main folder."},
  {"اجرای سخت‌گیرانه روی ویندوز اصلی\n\n","Strict launch on the host\n\n"},
  {"\n\nقبل از شروع، دسترسی مستقیم شبکه و ایجاد فرزند مستقیم محدود می‌شود. برنامهٔ چندفرایندی ممکن است کار نکند. اجرای عادی جایگزین نمی‌شود.\n\nمحفظه فقط با این دکمه یا میان‌بر محفظه فعال است. میان‌بر عادی، سرویس‌های مستقل و ارتباط از طریق برنامه‌های دیگر مشمول این محفظه نیستند. اگر جداسازی کامل لازم دارید از محیط ایزولهٔ بدون شبکه استفاده کنید.\n\nادامه می‌دهید؟","\n\nDirect network access and child process creation will be restricted before startup. Apps using multiple processes may not work. Sepehr will not retry with a normal launch.\n\nOnly this button and container shortcuts use the container. Regular shortcuts, independent services and communication through other apps are outside its scope. For stronger isolation, run in Windows Sandbox without networking.\n\nContinue?"},
  {"در حال بررسی مسیرها، قوانین مؤثر و محدودیت‌های پیش از اجرای برنامه…","Checking paths, effective rules and launch restrictions…"},
  {"اجرای سخت‌گیرانه آغاز شد. شناسهٔ فرایند ","Strict launch started. Process ID "},
  {"  •  محدودیت فقط برای همین اجراست.","  •  Restrictions apply to this launch only."},
  {"اجرای سخت‌گیرانه ادامه نیافت. اجرای عادی انجام نشد.","Strict launch stopped. No normal launch was attempted."},
  {"یک نمونه یا همراه شناخته‌شده هنوز اجراست. ابتدا آن را ببندید.\n","An instance or known companion is still running. Close it first.\n"},
  {"تنظیمات تغییر کرده است.","Settings changed."},
  {"آزمون ناموفق","Test failed"},
  {"آزمون‌ها موفق بودند","Tests passed"},
  {"پوسته • ","Theme • "},
  {"تاریک","Dark"},
  {"روشن","Light"},
  {"سیستم","System"},
  {"تهیه شده در گروه تیک لب - ادمین علوی فر   ","Tick Lab • Admin Alavifar   "},
  {"پیوند تلگرام باز نشد.","Could not open the Telegram link."},
  {"بله","Yes"},
  {"خیر","No"},
  {"انصراف","Cancel"},
  {"متوجه شدم","Got it"},
  {"، ",", "},
  {"زبان • فارسی","Language • English"},
  {"تغییر زبان به انگلیسی","Switch to Persian"},
  {"فایل برنامه تغییر کرده است.","The executable has changed."},
  {"وضعیت شبکه قابل تشخیص نیست.","Cannot determine network status."},
  {"رابط شبکهٔ فعال پیدا شد. اجرای برنامه متوقف شد.","Active network adapter detected. Launch stopped."},
  {"نام فایل معتبر نیست.","Invalid file name."},
  {"کپی پوشه در محیط موقت کامل نشد.","Could not copy the folder into Windows Sandbox."},
  {"فایل در محیط موقت پیدا نشد.","File not found in Windows Sandbox."},
 };
 internal static string T(string fa){return English?Pairs[fa]:fa;}
 internal static string Refresh(string value){
  if(string.IsNullOrEmpty(value))return value;
  foreach(var pair in Pairs)
   if(value==(English?pair.Key:pair.Value))return English?pair.Value:pair.Key;
  return value;
 }
 internal static string Message(string text){
  if(string.IsNullOrEmpty(text))return text;
  var lines=text.Split('\n');
  for(int i=0;i<lines.Length;i++){
   var line=lines[i];
   int pos=line.LastIndexOf(" • ",StringComparison.Ordinal);
   string prefix=pos<0?"":line.Substring(0,pos+3);
   string tail=line.Substring(prefix.Length);
   string bare=tail.TrimStart();
   prefix+=tail.Substring(0,tail.Length-bare.Length);
   tail=bare;
   string translated=Refresh(tail);
   if(translated==tail)foreach(var pair in Pairs){
    var from=English?pair.Key:pair.Value;
    var to=English?pair.Value:pair.Key;
    if(from.Length<8)continue;
    if(from.EndsWith(" ")&&tail.StartsWith(from,StringComparison.Ordinal)){translated=to+tail.Substring(from.Length);break;}
    if(from.StartsWith(" ")&&tail.EndsWith(from,StringComparison.Ordinal)){translated=tail.Substring(0,tail.Length-from.Length)+to;break;}
   }
   lines[i]=prefix+translated;
  }
  return string.Join("\n",lines);
 }
 internal static string Guest(string script){
  if(English)foreach(var pair in Pairs)
   if(pair.Key.Length>5)script=script.Replace("'"+pair.Key+"'","'"+pair.Value+"'").Replace("\""+pair.Key+"\"","\""+pair.Value+"\"");
  return script;
 }
}

partial class App {
 void ApplyLanguage(){
   w.Resources["OptionsText"]=Words("⚙  تنظیمات","⚙  Settings");
   w.FlowDirection=L.Direction;
   w.Language=System.Windows.Markup.XmlLanguage.GetLanguage(L.English?"en-US":"fa-IR");
   w.Resources["Title0"]=L.T("سپهر  |  دیوارهٔ آتش شخصی");
   w.Resources["Text1"]=L.T("سپهر");
   w.Resources["Text2"]=L.T("دیوارهٔ آتش شخصی");
   w.Resources["Text3"]=L.T("وضعیت اینترنت");
   w.Resources["Text4"]=L.T("آی‌پی محلی");
   w.Resources["Text5"]=L.T("مسیر خروجی");
   w.Resources["Text6"]=L.T("آی‌پی عمومی");
   w.Resources["Text7"]=L.T("موقعیت تقریبی");
   w.Resources["Content8"]=L.T("نمایش موقعیت");
   w.Resources["Content9"]=L.T("＋   برنامه‌های نصب‌شده");
   w.Resources["Content10"]=L.T("افزودن پوشه");
   w.Resources["Content11"]=L.T("افزودن فایل");
   w.Resources["Text12"]=L.T("فهرست برنامه‌ها");
   w.Resources["Content13"]=L.T("اجرای ایزوله");
   w.Resources["Content14"]=L.T("تطبیق با ویندوز");
   w.Resources["Content15"]=L.T("حالت پیشرفته");
   w.Resources["Content16"]=L.T("اجرای سخت‌گیرانه");
   w.Resources["ToolTip17"]=L.T("فقط برای یک ردیف مسدود • بدون مجوز شبکه و با منع فرزند مستقیم");
   w.Resources["Text18"]=L.T("حفاظت خودکار در حالت پیشرفته");
   w.Resources["Text19"]=L.T("برای محفظهٔ اختصاصی از میان‌بر سپهر یا اجرای سخت‌گیرانه استفاده کنید.");
   Table.Columns[0].Header=L.T("نام برنامه");
   Table.Columns[1].Header=L.T("حالت");
   Table.Columns[2].Header=L.T("محدوده");
   Table.Columns[3].Header=L.T("فایل‌ها");
   Table.Columns[4].Header=L.T("مسیر");
   Table.Columns[5].Header=L.T("وضعیت");
   w.Resources["Text26"]=L.T("هنوز برنامه‌ای اضافه نکرده‌اید");
   w.Resources["Text27"]=L.T("از بالای صفحه نام برنامه را جست‌وجو کنید یا پوشه و فایل آن را انتخاب کنید.");
   w.Resources["Text28"]=L.T("برای رفع «بررسی ناقص» روی ردیف کلیک کنید. برای انتخاب چند ردیف، کلید کنترل را نگه دارید.");
   w.Resources["Content29"]=L.T("قطع انتخاب‌ها");
   w.Resources["Content30"]=L.T("رفع قطع انتخاب‌ها");
   w.Resources["Content31"]=L.T("قطع کل فهرست");
   w.Resources["Content32"]=L.T("رفع قطع همه");
   w.Resources["Content33"]=L.T("جزئیات");
   w.Resources["Content34"]=L.T("حذف");
   w.Resources["Content35"]=L.T("بازبینی");
   w.Resources["Content36"]=L.T("راهنما");
   w.Resources["Content37"]=L.T("پوسته‌ • تاریک");
   w.Resources["ToolTip38"]=L.T("تغییر پوسته میان تاریک، روشن و سیستم");
   w.Resources["Content39"]=L.T("زبان • فارسی");
   w.Resources["ToolTip40"]=L.T("تغییر زبان به انگلیسی");
   w.Title=Release.Caption+L.T("  |  دیوارهٔ آتش شخصی");
   Text("ProductTitle").Text=Release.Caption;
   Text("Log").FlowDirection=Btn("LanguageButton").FlowDirection=Btn("Theme").FlowDirection=L.Direction;
   if(rows!=null){
    foreach(var row in rows){
     row.Status=L.Refresh(row.Status);
     row.Warning=L.Message(row.Warning);
    }
    Text("Log").Text=L.Message(Text("Log").Text);
    Text("Log").ToolTip=Text("Log").Text;
    var location=Btn("Geo");
    location.Content=L.Refresh(location.Content as string);
    location.ToolTip=L.Refresh(location.ToolTip as string);
    if(!isPreview)Network();
   }
   ApplyTheme();
 }
 bool isPreview;
 void LanguageInit(bool demo){
  isPreview=demo;
  ApplyLanguage();
  Btn("LanguageButton").Click+=delegate{
   if(busy||!Btn("Apps").IsEnabled)return;
   L.English=!L.English;
   ApplyLanguage();
   if(!demo)SavePreference("Language",L.English?"en":"fa");
  };
 }
}
