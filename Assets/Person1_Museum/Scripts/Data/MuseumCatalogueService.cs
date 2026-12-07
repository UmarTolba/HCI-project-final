using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace GameMuseum.Person1.Data
{
    /// <summary>
    /// Provides game and controller catalogue data for Person 1's UI.
    /// Loads a shared JSON catalogue from StreamingAssets/museum_catalogue.json when available,
    /// and falls back to minimal clearly-marked placeholder entries until Person 4 finalizes content.
    /// </summary>
    public class MuseumCatalogueService
    {
        public const string SharedCatalogueFileName = "museum_catalogue.json";

        public List<GameRecord> Games { get; } = new List<GameRecord>();
        public List<ControllerRecord> Controllers { get; } = new List<ControllerRecord>();
        public bool UsingPlaceholderData { get; private set; }

        public void Load()
        {
            Games.Clear();
            Controllers.Clear();
            UsingPlaceholderData = false;

            string streamingPath = Path.Combine(Application.streamingAssetsPath, SharedCatalogueFileName);
            if (File.Exists(streamingPath))
            {
                try
                {
                    string json = File.ReadAllText(streamingPath);
                    MuseumCataloguePayload payload = JsonUtility.FromJson<MuseumCataloguePayload>(json);
                    if (payload != null && payload.games != null && payload.games.Length > 0)
                    {
                        Games.AddRange(payload.games);
                        if (payload.controllers != null)
                            Controllers.AddRange(payload.controllers);
                        return;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[MuseumCatalogueService] Failed to parse {streamingPath}: {ex.Message}. Falling back to placeholders.");
                }
            }

            UsingPlaceholderData = true;
            PopulatePlaceholderCatalogue();
        }

        public GameRecord FindGameByIdOrName(string query)
        {
            if (string.IsNullOrWhiteSpace(query) || Games.Count == 0)
                return null;

            string needle = query.Trim();
            foreach (GameRecord g in Games)
            {
                if (string.Equals(g.id, needle, StringComparison.OrdinalIgnoreCase) ||
                    (g.title != null && (
                        string.Equals(g.title.en, needle, StringComparison.OrdinalIgnoreCase) ||
                        (!string.IsNullOrEmpty(g.title.en) && g.title.en.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0))))
                {
                    return g;
                }
            }
            return null;
        }

        public List<string> GetComparisonGroups()
        {
            var groups = new List<string>();
            foreach (ControllerRecord c in Controllers)
            {
                if (!string.IsNullOrEmpty(c.comparisonGroup) && !groups.Contains(c.comparisonGroup))
                    groups.Add(c.comparisonGroup);
            }
            return groups;
        }

        public List<ControllerRecord> GetControllersInGroup(string group)
        {
            var result = new List<ControllerRecord>();
            foreach (ControllerRecord c in Controllers)
            {
                if (string.Equals(c.comparisonGroup, group, StringComparison.OrdinalIgnoreCase))
                    result.Add(c);
            }
            return result;
        }

        public string FindComparisonGroupForController(string controllerName)
        {
            if (string.IsNullOrWhiteSpace(controllerName))
                return null;

            string needle = controllerName.Trim();
            foreach (ControllerRecord c in Controllers)
            {
                if (string.Equals(c.id, needle, StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrEmpty(c.displayName) &&
                     (string.Equals(c.displayName, needle, StringComparison.OrdinalIgnoreCase) ||
                      c.displayName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0 ||
                      needle.IndexOf(c.displayName, StringComparison.OrdinalIgnoreCase) >= 0)))
                {
                    return c.comparisonGroup;
                }
            }
            return null;
        }

        private void PopulatePlaceholderCatalogue()
        {
            // Placeholder sample entries aligned with AGENTS.md hardware/examples.
            // Person 4 owns the final curated game titles, descriptions, and video paths.
            Games.Add(new GameRecord
            {
                id = "placeholder_game_1",
                title = new LocalizedText("Exhibit 01: Tactical Action Era (Sample)", "المعرض ٠١: عصر ألعاب الحركة التكتيكية (نموذج)"),
                platformGeneration = new LocalizedText("7th–8th Gen (Xbox 360 / PS3 / Xbox One)", "الجيل السابع والثامن (Xbox 360 / PS3)"),
                releaseYear = 2007,
                summary = new LocalizedText(
                    "Placeholder exhibit slot awaiting Person 4's finalized game title and description. Demonstrates scrollable museum details, trailer playback, and quiz/puzzle flow.",
                    "نموذج مؤقت للمعرض بانتظار اعتماد العناوين والوصف النهائي من الشخص الرابع. يعرض هذا النموذج تفاصيل قابلة للتمرير وتشغيل العرض التشويقي والاختبار."),
                historyDetails = new LocalizedText(
                    "Historical Context (Placeholder):\n" +
                    "• Dual-analog camera control and online multiplayer lobbies standardized modern console action games.\n" +
                    "• High-definition 720p/1080p pipelines and shader-driven lighting transformed physical disc releases.\n" +
                    "• Physical optical media cases included printed manuals and cover art suitable for AR image-target recognition.\n\n" +
                    "Hardware Integration Notes:\n" +
                    "• Present a physical Xbox 360, PS3, or PS4 controller to the camera to inspect generation upgrades.\n" +
                    "• Place the corresponding game case in AR View to trigger Person 3's Vuforia 3D character.",
                    "السياق التاريخي (نموذج مؤقت):\n" +
                    "• ساهم التحكم بعصاتي التحريك المزدوجتين واللعب الجماعي عبر الشبكة في توحيد معايير ألعاب الجيل السابع.\n" +
                    "• أحدثت دقة العرض العالية والإضاءة المتقدمة نقلة نوعية في تصميم البيئات والشخصيات.\n" +
                    "• تضم علب الأقراص الفيزيائية أغلفة مطبوعة مناسبة للتعرف عليها عبر الواقع المعزز.\n\n" +
                    "ملاحظات التكامل:\n" +
                    "• اعرض وحدة تحكم Xbox 360 أو PS3 أمام الكاميرا لمقارنة الأجيال.\n" +
                    "• ضع غلاف اللعبة في عرض الواقع المعزز لتشغيل نموذج الشخص الثالث."),
                trailerPath = "Videos/sample_trailer_1.mp4",
                educationalVideoPath = "Videos/history_50s_console_evolution.mp4",
                vuforiaTargetId = "target_game_1",
                characterId = "char_placeholder_1",
                quizQuestions = new[]
                {
                    new QuizQuestionRecord
                    {
                        question = new LocalizedText(
                            "Which hardware shift defined the 7th console generation (Xbox 360 / PS3)?",
                            "ما التحول التقني الأبرز في الجيل السابع لأجهزة الألعاب (Xbox 360 / PS3)؟"),
                        options = new[]
                        {
                            new LocalizedText("HD output, wireless controllers & online storefronts", "العرض عالي الدقة ووحدات التحكم اللاسلكية والمتاجر الرقمية"),
                            new LocalizedText("8-bit cartridge memory only", "خراطيش ٨ بت فقط"),
                            new LocalizedText("Monochrome CRT displays", "شاشات أحادية اللون")
                        },
                        correctIndex = 0
                    },
                    new QuizQuestionRecord
                    {
                        question = new LocalizedText(
                            "Which technology in our museum tracks the physical radial pie-menu puck?",
                            "ما التقنية المستخدمة في متحفنا لتتبع القرص الملموس للقائمة الدائرية؟"),
                        options = new[]
                        {
                            new LocalizedText("Vuforia Cloud Only", "Vuforia السحابية فقط"),
                            new LocalizedText("TUIO tangible marker protocol", "بروتوكول TUIO للأجسام الملموسة"),
                            new LocalizedText("Bluetooth Audio", "بلوتوث الصوتي")
                        },
                        correctIndex = 1
                    }
                }
            });

            Games.Add(new GameRecord
            {
                id = "placeholder_game_2",
                title = new LocalizedText("Exhibit 02: Adaptive Controller Era (Sample)", "المعرض ٠٢: عصر وحدات التحكم التفاعلية (نموذج)"),
                platformGeneration = new LocalizedText("8th–9th Gen (PS4 / PS5 / Switch)", "الجيل الثامن والتاسع (PS4 / PS5 / Switch)"),
                releaseYear = 2017,
                summary = new LocalizedText(
                    "Placeholder exhibit focusing on haptic feedback, adaptive triggers, motion gyro, and hybrid handheld-to-TV play.",
                    "نموذج مؤقت يركز على الاهتزاز اللمسي المتقدم والأزرار التكيفية ومستشعرات الحركة واللعب الهجين."),
                historyDetails = new LocalizedText(
                    "Historical Context (Placeholder):\n" +
                    "• Modern controllers moved beyond simple rumble motors toward HD haptics, touchpads, and adaptive trigger resistance.\n" +
                    "• Detachable Joy-Con controllers introduced modular local multiplayer right out of the box.\n" +
                    "• Solid-state storage (SSD) dramatically reduced loading times across 9th-generation systems.\n\n" +
                    "Educational Clip (~50s):\n" +
                    "• Switch to the Trailer & Video tab and choose '50s History Video' to preview the educational media slot.",
                    "السياق التاريخي (نموذج مؤقت):\n" +
                    "• تطورت وحدات التحكم الحديثة نحو الاهتزاز عالي الدقة ولوحات اللمس والمحفزات التكيفية.\n" +
                    "• أتاحت وحدات Joy-Con القابلة للفصل تجربة لعب جماعي مرنة على الشاشات المحمولة والمنزلية.\n" +
                    "• خفضت وسائط التخزين السريعة SSD أزمنة التحميل بشكل كبير في الجيل التاسع."),
                trailerPath = "Videos/sample_trailer_2.mp4",
                educationalVideoPath = "Videos/history_50s_haptics_controllers.mp4",
                vuforiaTargetId = "target_game_2",
                characterId = "char_placeholder_2",
                quizQuestions = new[]
                {
                    new QuizQuestionRecord
                    {
                        question = new LocalizedText(
                            "Which PlayStation controller introduced adaptive triggers and voice-coil haptics?",
                            "أي وحدة تحكم من PlayStation قدمت المحفزات التكيفية والاهتزاز اللمسي المتقدم؟"),
                        options = new[]
                        {
                            new LocalizedText("PS3 DualShock 3", "PS3 DualShock 3"),
                            new LocalizedText("PS4 DualShock 4", "PS4 DualShock 4"),
                            new LocalizedText("PS5 DualSense", "PS5 DualSense")
                        },
                        correctIndex = 2
                    }
                }
            });

            Games.Add(new GameRecord
            {
                id = "placeholder_game_3",
                title = new LocalizedText("Exhibit 03: Hybrid Portable Era (Sample)", "المعرض ٠٣: عصر الأجهزة الهجينة (نموذج)"),
                platformGeneration = new LocalizedText("Switch 1 / Switch 2 Era", "جيل Switch 1 و Switch 2"),
                releaseYear = 2020,
                summary = new LocalizedText(
                    "Placeholder exhibit highlighting portable-docked transitions and magnetic/rail modular Joy-Con ergonomics.",
                    "نموذج مؤقت يستعرض التحول بين اللعب المحمول والمنزلي وتطور وحدات Joy-Con."),
                historyDetails = new LocalizedText(
                    "Historical Context (Placeholder):\n" +
                    "• Unified handheld and living-room gaming into a single cartridge and digital ecosystem.\n" +
                    "• Split Joy-Con design enabled tabletop, handheld, and dual-grip play modes.\n" +
                    "• Next-gen Switch hardware expanded ergonomics, magnetic attachment, and display/upscaling fidelity.",
                    "السياق التاريخي (نموذج مؤقت):\n" +
                    "• دمج اللعب المحمول والمنزلي في جهاز واحد متكامل.\n" +
                    "• سمح تصميم Joy-Con المنفصل بأنماط لعب متعددة.\n" +
                    "• حسّن الجيل الأحدث بيئة الاستخدام والدقة الرسومية."),
                trailerPath = "Videos/sample_trailer_3.mp4",
                educationalVideoPath = "Videos/history_50s_hybrid_consoles.mp4",
                vuforiaTargetId = "target_game_3",
                characterId = "char_placeholder_3",
                quizQuestions = new[]
                {
                    new QuizQuestionRecord
                    {
                        question = new LocalizedText(
                            "What distinguishes the Switch family from traditional home-only consoles?",
                            "ما الذي يميز عائلة Switch عن الأجهزة المنزلية التقليدية؟"),
                        options = new[]
                        {
                            new LocalizedText("Hybrid docked TV + portable handheld design", "التصميم الهجين بين التلفاز واللعب المحمول"),
                            new LocalizedText("Requires a wired telephone modem", "تتطلب مودم هاتف سلكي"),
                            new LocalizedText("No detachable controllers", "عدم وجود وحدات تحكم قابلة للفصل")
                        },
                        correctIndex = 0
                    }
                }
            });

            // Required controller comparison groups from AGENTS.md §2 & §5:
            // 1. Xbox 360 vs Xbox One
            Controllers.Add(new ControllerRecord
            {
                id = "xbox_360",
                displayName = "Xbox 360",
                comparisonGroup = "Xbox 360 vs Xbox One",
                platform = new LocalizedText("Xbox 360", "إكس بوكس 360"),
                generation = new LocalizedText("7th Generation (2005)", "الجيل السابع (٢٠٠٥)"),
                releaseYear = 2005,
                description = new LocalizedText(
                    "Established the modern asymmetric thumbstick layout and analog triggers as an industry standard.",
                    "رسّخ تخطيط عصي التحكم غير المتماثل والمحفزات التناظرية كمعيار حديث في الصناعة."),
                keyFeatures = new LocalizedText(
                    "• Asymmetric sticks & concave triggers\n• Central Xbox Guide button & 4-quadrant LED ring\n• 2.4 GHz wireless or wired USB",
                    "• عصي تحكم غير متماثلة ومحفزات مقعرة\n• زر Xbox المركزي وحلقة إضاءة رباعية\n• اتصال لاسلكي ٢.٤ جيجاهرتز أو سلكي"),
                improvements = new LocalizedText(
                    "Baseline for Xbox ergonomics; disc-style D-pad was less precise for 2D fighters.",
                    "نقطة الأساس لراحة اليد في إكس بوكس؛ لوحة الاتجاهات القرصية كانت أقل دقة.")
            });

            Controllers.Add(new ControllerRecord
            {
                id = "xbox_one",
                displayName = "Xbox One",
                comparisonGroup = "Xbox 360 vs Xbox One",
                platform = new LocalizedText("Xbox One", "إكس بوكس ون"),
                generation = new LocalizedText("8th Generation (2013)", "الجيل الثامن (٢٠١٣)"),
                releaseYear = 2013,
                description = new LocalizedText(
                    "Refined the 360 shell with impulse triggers, a flush battery bay, and a crisp cross D-pad.",
                    "طوّر تصميم 360 بإضافة محفزات اهتزاز مستقلة وحجرة بطارية مدمجة ولوحة اتجاهات متقاطعة."),
                keyFeatures = new LocalizedText(
                    "• Impulse triggers (dedicated trigger rumble motors)\n• Precision 4-way cross D-pad\n• Textured thumbsticks & flush rear compartment",
                    "• محركات اهتزاز مستقلة داخل المحفزات\n• لوحة اتجاهات متقاطعة دقيقة\n• عصي تحكم محسّنة الملمس"),
                improvements = new LocalizedText(
                    "Over 40 refinements vs Xbox 360: better D-pad, trigger haptics, and lower-latency wireless.",
                    "أكثر من ٤٠ تحسيناً مقارنة بـ Xbox 360: لوحة اتجاهات أدق واهتزاز في المحفزات وزمن استجابة أقل.")
            });

            // 2. PS3 vs PS4 vs PS5
            Controllers.Add(new ControllerRecord
            {
                id = "ps3",
                displayName = "PS3 DualShock 3",
                comparisonGroup = "PS3 vs PS4 vs PS5",
                platform = new LocalizedText("PlayStation 3", "بلايستيشن ٣"),
                generation = new LocalizedText("7th Generation (2006/2007)", "الجيل السابع (٢٠٠٦/٢٠٠٧)"),
                releaseYear = 2007,
                description = new LocalizedText(
                    "Classic lightweight symmetric DualShock silhouette with Sixaxis motion sensing and Mini-USB charging.",
                    "تصميم DualShock الكلاسيكي الخفيف مع استشعار حركة Sixaxis وشحن Mini-USB."),
                keyFeatures = new LocalizedText(
                    "• Symmetric analog sticks\n• Sixaxis 6-axis motion sensing\n• Dual rumble motors & Mini-USB",
                    "• عصي تحكم متماثلة\n• استشعار حركة سداسي المحاور Sixaxis\n• محركا اهتزاز ومنفذ Mini-USB"),
                improvements = new LocalizedText(
                    "Lightweight frame, though convex L2/R2 triggers lacked ergonomic curvature.",
                    "وزن خفيف، لكن أزرار L2/R2 المحدبة كانت أقل راحة عند الضغط المستمر.")
            });

            Controllers.Add(new ControllerRecord
            {
                id = "ps4",
                displayName = "PS4 DualShock 4",
                comparisonGroup = "PS3 vs PS4 vs PS5",
                platform = new LocalizedText("PlayStation 4", "بلايستيشن ٤"),
                generation = new LocalizedText("8th Generation (2013)", "الجيل الثامن (٢٠١٣)"),
                releaseYear = 2013,
                description = new LocalizedText(
                    "Major ergonomic redesign adding a clickable capacitive touchpad, light bar, speaker, and 3.5mm jack.",
                    "إعادة تصميم شاملة أضافت لوحة لمس وشريط إضاءة ومكبر صوت ومنفذ سماعة ٣.٥ ملم."),
                keyFeatures = new LocalizedText(
                    "• 2-point capacitive touchpad\n• Integrated light bar & mono speaker\n• Concave L2/R2 triggers & Share button",
                    "• لوحة لمس تفاعلية\n• شريط إضاءة ومكبر صوت مدمج\n• أزرار L2/R2 مقعرة وزر Share"),
                improvements = new LocalizedText(
                    "Better grip, concave sticks/triggers, and built-in audio vs PS3 DualShock 3.",
                    "قبضة أفضل وعصي وأزرار مقعرة وصوت مدمج مقارنة بـ PS3.")
            });

            Controllers.Add(new ControllerRecord
            {
                id = "ps5",
                displayName = "PS5 DualSense",
                comparisonGroup = "PS3 vs PS4 vs PS5",
                platform = new LocalizedText("PlayStation 5", "بلايستيشن ٥"),
                generation = new LocalizedText("9th Generation (2020)", "الجيل التاسع (٢٠٢٠)"),
                releaseYear = 2020,
                description = new LocalizedText(
                    "Next-gen sensory controller featuring voice-coil haptic actuators, adaptive triggers, and built-in mic array.",
                    "وحدة تحكم من الجيل التاسع بمشغلات اهتزاز صوتية دقيقة ومحفزات تكيفية وميكروفون مدمج."),
                keyFeatures = new LocalizedText(
                    "• Dual-actuator HD haptic feedback\n• Motorized adaptive L2/R2 resistance\n• USB-C, Create button & built-in mic",
                    "• اهتزاز لمسي عالي الدقة\n• مقاومة تكيفية ميكانيكية في L2/R2\n• منفذ USB-C وميكروفون مدمج"),
                improvements = new LocalizedText(
                    "Replaces traditional rumble with texture-rich haptics and dynamic trigger tension vs DualShock 4.",
                    "تستبدل الاهتزاز التقليدي بمحاكاة الملمس ومقاومة الأزرار الديناميكية مقارنة بـ PS4.")
            });

            // 3. Switch 1 vs Switch 2
            Controllers.Add(new ControllerRecord
            {
                id = "switch_1",
                displayName = "Switch 1 Joy-Cons",
                comparisonGroup = "Switch 1 vs Switch 2",
                platform = new LocalizedText("Nintendo Switch", "نينتندو سويتش ١"),
                generation = new LocalizedText("Hybrid Era (2017)", "الجيل الهجين (٢٠١٧)"),
                releaseYear = 2017,
                description = new LocalizedText(
                    "Modular left/right slide-rail controllers enabling handheld, docked, or split 2-player sessions.",
                    "وحدات تحكم معيارية تنزلق على سكة جانبية وتعمل كوحدة واحدة أو لوحدتي تحكم للاعبين."),
                keyFeatures = new LocalizedText(
                    "• Mechanical slide-rail attachment\n• HD Rumble & gyro/accelerometer\n• IR motion camera on right Joy-Con",
                    "• تثبيت ميكانيكي بالسكة الجانبية\n• اهتزاز HD Rumble ومستشعر حركة\n• كاميرا أشعة تحت الحمراء في Joy-Con الأيمن"),
                improvements = new LocalizedText(
                    "Pioneered split modular play; compact sticks and small SL/SR buttons in single-Joy-Con mode.",
                    "ابتكرت اللعب المنفصل المرن، لكن حجمها الصغير وأزرار SL/SR كانت محدودة.")
            });

            Controllers.Add(new ControllerRecord
            {
                id = "switch_2",
                displayName = "Switch 2 Controllers",
                comparisonGroup = "Switch 1 vs Switch 2",
                platform = new LocalizedText("Nintendo Switch 2", "نينتندو سويتش ٢"),
                generation = new LocalizedText("Next-Gen Hybrid (2025)", "الجيل الهجين الجديد (٢٠٢٥)"),
                releaseYear = 2025,
                description = new LocalizedText(
                    "Larger ergonomic Joy-Con 2 controllers with magnetic snap attachment, improved sticks, and optical mouse-like sensor.",
                    "وحدات Joy-Con 2 أكبر حجماً بتثبيت مغناطيسي محسّن وعصي أدق ومستشعر حركة/فأرة بصري."),
                keyFeatures = new LocalizedText(
                    "• Magnetic snap attachment & release lever\n• Larger SL/SR buttons & taller sticks\n• Optical sensor mode & C button",
                    "• تثبيت مغناطيسي سريع مع زر تحرير\n• أزرار SL/SR أكبر وعصي تحكم مريحة\n• نمط مستشعر بصري وزر C"),
                improvements = new LocalizedText(
                    "Upgrades ergonomics, attachment speed, and control versatility compared to Switch 1 Joy-Cons.",
                    "تحسّن الراحة وسرعة التثبيت المغناطيسي ودقة التحكم مقارنة بـ Switch 1.")
            });
        }
    }
}
