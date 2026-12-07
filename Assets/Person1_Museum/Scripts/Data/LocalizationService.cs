using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace GameMuseum.Person1.Data
{
    /// <summary>
    /// Handles English/Arabic localization, Arabic contextual glyph shaping for TextMeshPro,
    /// and runtime creation of a dynamic OS fallback font asset so Arabic renders cleanly.
    /// </summary>
    public static class LocalizationService
    {
        private static readonly Dictionary<string, LocalizedText> Strings = new Dictionary<string, LocalizedText>
        {
            { "app.title", new LocalizedText("Interactive Video Game Museum", "متحف ألعاب الفيديو التفاعلي") },
            { "app.subtitle", new LocalizedText("Tangible TUIO Exhibit Kiosk", "منصة المعرض الملموسة TUIO") },
            { "lang.toggle", new LocalizedText("العربية", "English") },
            { "nav.back", new LocalizedText("Back to Pie Menu", "العودة للقائمة الدائرية") },
            { "nav.prev_game", new LocalizedText("< Prev Game", "< اللعبة السابقة") },
            { "nav.next_game", new LocalizedText("Next Game >", "اللعبة التالية >") },
            { "status.tuio_live", new LocalizedText("TUIO Live", "TUIO متصل") },
            { "status.tuio_sim", new LocalizedText("TUIO Fallback (Mouse/Keys)", "وضع تجريبي (فأرة/لوحة مفاتيح)") },
            { "status.placeholder_badge", new LocalizedText("Sample Catalogue (Awaiting P4 Data)", "بيانات تجريبية (بانتظار الشخص ٤)") },
            { "status.detected_none", new LocalizedText("No physical object detected yet", "لم يتم رصد جسم فيزيائي بعد") },
            { "status.visitor_guest", new LocalizedText("Visitor: Guest", "الزائر: ضيف") },

            // Pie slices (6 sections)
            { "pie.details", new LocalizedText("Game Info", "معلومات اللعبة") },
            { "pie.trailer", new LocalizedText("Trailer & Video", "العرض والفيديو") },
            { "pie.activity", new LocalizedText("Quiz & Puzzle", "الاختبار واللغز") },
            { "pie.compare", new LocalizedText("Controllers", "مقارنة الأذرع") },
            { "pie.ar", new LocalizedText("AR Character", "الواقع المعزز") },
            { "pie.hub", new LocalizedText("Next Exhibit", "المعرض التالي") },

            { "pie.hint", new LocalizedText("Rotate TUIO puck (or Q/E / Mouse) • Dwell or Click / Enter to Confirm", "أدر قرص TUIO (أو Q/E أو الفأرة) • انتظر للتأكيد أو اضغط Enter") },

            // Details screen
            { "details.header", new LocalizedText("Game Information & History", "معلومات اللعبة والتاريخ") },
            { "details.scroll_hint", new LocalizedText("Scroll text below or use Up/Down keys", "مرر النص أدناه أو استخدم الأسهم") },

            // Video screen
            { "video.header", new LocalizedText("Trailer & 50s Educational Video", "العرض التشويقي والفيديو التعليمي") },
            { "video.mode_trailer", new LocalizedText("Game Trailer", "العرض التشويقي") },
            { "video.mode_edu", new LocalizedText("50s Gaming History Video", "فيديو تاريخ الألعاب (٥٠ ثانية)") },
            { "video.play", new LocalizedText("Play", "تشغيل") },
            { "video.pause", new LocalizedText("Pause", "إيقاف مؤقت") },
            { "video.restart", new LocalizedText("Restart", "إعادة") },
            { "video.missing_clip", new LocalizedText("Video file not found in StreamingAssets yet. Playback controls are wired and ready once media files are added.", "ملف الفيديو غير موجود في StreamingAssets بعد. عناصر التشغيل جاهزة فور إضافة الفيديو.") },

            // Quiz / Puzzle / Activity screen
            { "qpa.header", new LocalizedText("Interactive Quiz, Puzzle & Activity", "الاختبار واللغز والنشاط التفاعلي") },
            { "qpa.tab_quiz", new LocalizedText("Quiz", "الاختبار") },
            { "qpa.tab_puzzle", new LocalizedText("3x3 Era Puzzle", "لغز الترتيب ٣×٣") },
            { "qpa.tab_activity", new LocalizedText("Hardware Activity", "نشاط الأجهزة") },
            { "qpa.next_q", new LocalizedText("Next Question", "السؤال التالي") },
            { "qpa.reset_q", new LocalizedText("Restart Quiz", "إعادة الاختبار") },
            { "qpa.shuffle", new LocalizedText("Shuffle Tiles", "خلط القطع") },
            { "qpa.puzzle_solved", new LocalizedText("Puzzle Solved! Great job.", "تم حل اللغز بنجاح!") },
            { "qpa.activity_prompt", new LocalizedText("Match the museum hardware capability to the correct console generation:", "طابق ميزة العتاد مع جيل الجهاز الصحيح:") },

            // Controller comparison screen
            { "compare.header", new LocalizedText("Controller Generation Comparison", "مقارنة أجيال وحدات التحكم") },
            { "compare.group_xbox", new LocalizedText("Xbox 360 vs Xbox One", "Xbox 360 مقابل Xbox One") },
            { "compare.group_ps", new LocalizedText("PS3 vs PS4 vs PS5", "PS3 مقابل PS4 مقابل PS5") },
            { "compare.group_switch", new LocalizedText("Switch 1 vs Switch 2", "Switch 1 مقابل Switch 2") },

            // AR View screen (Person 3 integration slot)
            { "ar.header", new LocalizedText("AR Character Display (Person 3 Integration)", "عرض شخصية الواقع المعزز (تكامل الشخص ٣)") },
            { "ar.instructions", new LocalizedText("Present the physical game case to the Vuforia camera. When Person 3's AR scene/prefab is linked, it activates automatically inside this host.", "وجّه غلاف اللعبة الفيزيائي إلى كاميرا Vuforia. عند ربط مشهد الشخص الثالث سيتم تشغيله تلقائياً هنا.") },
            { "ar.launch_scene", new LocalizedText("Load Linked AR Scene", "تحميل مشهد الواقع المعزز") },
            { "ar.simulate_target", new LocalizedText("Simulate AR Target Found", "محاكاة رصد الغلاف") },

            // Dev Event Simulator
            { "sim.toggle", new LocalizedText("Simulate P4 Event", "محاكاة حدث P4") },
            { "sim.xbox", new LocalizedText("Detect Xbox 360", "رصد Xbox 360") },
            { "sim.ps5", new LocalizedText("Detect PS5", "رصد PS5") },
            { "sim.game", new LocalizedText("Detect Game Box", "رصد علبة لعبة") }
        };

        private static TMP_FontAsset _arabicFallbackFont;
        private static bool _fallbackRegistered;

        public static string Get(string key, MuseumLanguage lang)
        {
            if (Strings.TryGetValue(key, out LocalizedText entry))
                return entry.Get(lang);
            return key;
        }

        /// <summary>
        /// Ensures TMP has an OS-backed dynamic Arabic fallback font registered on TMP_Settings
        /// without requiring external third-party font packages.
        /// </summary>
        public static void EnsureArabicFallbackFont()
        {
            if (_fallbackRegistered)
                return;
            _fallbackRegistered = true;

            try
            {
                string fontPath = FindArabicCapableFontPath();
                if (string.IsNullOrEmpty(fontPath))
                {
                    Debug.LogWarning("[LocalizationService] No Arabic-capable .ttf found (checked StreamingAssets/Fonts and OS font folders).");
                    return;
                }

                _arabicFallbackFont = TMP_FontAsset.CreateFontAsset(
                    fontPath, 0, 48, 5, GlyphRenderMode.SDFAA, 1024, 1024);
                if (_arabicFallbackFont == null)
                {
                    Debug.LogWarning($"[LocalizationService] Failed to create font asset from '{fontPath}'.");
                    return;
                }
                Debug.Log($"[LocalizationService] Arabic fallback font loaded from '{fontPath}'.");

                _arabicFallbackFont.name = "RuntimeArabicFallbackSDF";
                _arabicFallbackFont.atlasPopulationMode = AtlasPopulationMode.Dynamic;

                if (TMP_Settings.fallbackFontAssets != null && !TMP_Settings.fallbackFontAssets.Contains(_arabicFallbackFont))
                    TMP_Settings.fallbackFontAssets.Add(_arabicFallbackFont);

                if (TMP_Settings.defaultFontAsset != null)
                {
                    if (TMP_Settings.defaultFontAsset.fallbackFontAssetTable == null)
                        TMP_Settings.defaultFontAsset.fallbackFontAssetTable = new List<TMP_FontAsset>();
                    if (!TMP_Settings.defaultFontAsset.fallbackFontAssetTable.Contains(_arabicFallbackFont))
                        TMP_Settings.defaultFontAsset.fallbackFontAssetTable.Add(_arabicFallbackFont);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[LocalizationService] Could not create Arabic fallback font: {ex.Message}");
            }
        }

        private static string FindArabicCapableFontPath()
        {
            string streamingFonts = Path.Combine(Application.streamingAssetsPath, "Fonts");
            if (Directory.Exists(streamingFonts))
            {
                foreach (string file in Directory.GetFiles(streamingFonts, "*.ttf"))
                    return file;
            }

            string[] candidates =
            {
                "/System/Library/Fonts/Supplemental/Arial Unicode.ttf",
                "/System/Library/Fonts/Supplemental/Tahoma.ttf",
                "/System/Library/Fonts/GeezaPro.ttc",
                "/System/Library/Fonts/Supplemental/Arial.ttf",
                @"C:\Windows\Fonts\tahoma.ttf",
                @"C:\Windows\Fonts\arial.ttf",
                "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
            };

            foreach (string path in candidates)
            {
                if (File.Exists(path))
                    return path;
            }
            return null;
        }

        /// <summary>
        /// Sets text on a TextMeshProUGUI component, applying Arabic contextual presentation shaping
        /// and TMP RTL toggle when Arabic is active.
        /// </summary>
        public static void ApplyText(TextMeshProUGUI label, string text, MuseumLanguage lang, bool centerAlign = false)
        {
            if (label == null)
                return;

            EnsureArabicFallbackFont();

            if (ContainsArabic(text))
            {
                label.isRightToLeftText = true;
                label.text = ShapeArabicForTmpRtl(text);
                if (!centerAlign)
                {
                    label.alignment = PreserveVerticalAlignment(
                        label.alignment,
                        lang == MuseumLanguage.Arabic ? HorizontalAlignmentOptions.Right : HorizontalAlignmentOptions.Left);
                }
            }
            else
            {
                label.isRightToLeftText = false;
                label.text = text ?? string.Empty;
                if (!centerAlign)
                    label.alignment = PreserveVerticalAlignment(label.alignment, HorizontalAlignmentOptions.Left);
            }
        }

        private static TextAlignmentOptions PreserveVerticalAlignment(TextAlignmentOptions current, HorizontalAlignmentOptions targetHorizontal)
        {
            int vertical = (int)current & 0xFF00;
            if (vertical == 0)
                vertical = (int)TextAlignmentOptions.TopLeft & 0xFF00;
            return (TextAlignmentOptions)(vertical | (int)targetHorizontal);
        }

        private static bool ContainsArabic(string s)
        {
            if (string.IsNullOrEmpty(s))
                return false;
            foreach (char c in s)
            {
                if (c >= 0x0600 && c <= 0x06FF)
                    return true;
            }
            return false;
        }

        // Contextual forms: [isolated, final, initial, medial]
        private static readonly Dictionary<char, char[]> ArabicForms = new Dictionary<char, char[]>
        {
            { '\u0621', new[] { '\uFE80', '\uFE80', '\uFE80', '\uFE80' } }, // Hamza
            { '\u0622', new[] { '\uFE81', '\uFE82', '\uFE81', '\uFE82' } }, // Alef Madda
            { '\u0623', new[] { '\uFE83', '\uFE84', '\uFE83', '\uFE84' } }, // Alef Hamza Above
            { '\u0624', new[] { '\uFE85', '\uFE86', '\uFE85', '\uFE86' } }, // Waw Hamza
            { '\u0625', new[] { '\uFE87', '\uFE88', '\uFE87', '\uFE88' } }, // Alef Hamza Below
            { '\u0626', new[] { '\uFE89', '\uFE8A', '\uFE8B', '\uFE8C' } }, // Yeh Hamza
            { '\u0627', new[] { '\uFE8D', '\uFE8E', '\uFE8D', '\uFE8E' } }, // Alef
            { '\u0628', new[] { '\uFE8F', '\uFE90', '\uFE91', '\uFE92' } }, // Beh
            { '\u0629', new[] { '\uFE93', '\uFE94', '\uFE93', '\uFE94' } }, // Teh Marbuta
            { '\u062A', new[] { '\uFE95', '\uFE96', '\uFE97', '\uFE98' } }, // Teh
            { '\u062B', new[] { '\uFE99', '\uFE9A', '\uFE9B', '\uFE9C' } }, // Theh
            { '\u062C', new[] { '\uFE9D', '\uFE9E', '\uFE9F', '\uFEA0' } }, // Jeem
            { '\u062D', new[] { '\uFEA1', '\uFEA2', '\uFEA3', '\uFEA4' } }, // Hah
            { '\u062E', new[] { '\uFEA5', '\uFEA6', '\uFEA7', '\uFEA8' } }, // Khah
            { '\u062F', new[] { '\uFEA9', '\uFEAA', '\uFEA9', '\uFEAA' } }, // Dal
            { '\u0630', new[] { '\uFEAB', '\uFEAC', '\uFEAB', '\uFEAC' } }, // Thal
            { '\u0631', new[] { '\uFEAD', '\uFEAE', '\uFEAD', '\uFEAE' } }, // Reh
            { '\u0632', new[] { '\uFEAF', '\uFEB0', '\uFEAF', '\uFEB0' } }, // Zain
            { '\u0633', new[] { '\uFEB1', '\uFEB2', '\uFEB3', '\uFEB4' } }, // Seen
            { '\u0634', new[] { '\uFEB5', '\uFEB6', '\uFEB7', '\uFEB8' } }, // Sheen
            { '\u0635', new[] { '\uFEB9', '\uFEBA', '\uFEBB', '\uFEBC' } }, // Sad
            { '\u0636', new[] { '\uFEBD', '\uFEBE', '\uFEBF', '\uFEC0' } }, // Dad
            { '\u0637', new[] { '\uFEC1', '\uFEC2', '\uFEC3', '\uFEC4' } }, // Tah
            { '\u0638', new[] { '\uFEC5', '\uFEC6', '\uFEC7', '\uFEC8' } }, // Zah
            { '\u0639', new[] { '\uFEC9', '\uFECA', '\uFECB', '\uFECC' } }, // Ain
            { '\u063A', new[] { '\uFECD', '\uFECE', '\uFECF', '\uFED0' } }, // Ghain
            { '\u0641', new[] { '\uFED1', '\uFED2', '\uFED3', '\uFED4' } }, // Feh
            { '\u0642', new[] { '\uFED5', '\uFED6', '\uFED7', '\uFED8' } }, // Qaf
            { '\u0643', new[] { '\uFED9', '\uFEDA', '\uFEDB', '\uFEDC' } }, // Kaf
            { '\u0644', new[] { '\uFEDD', '\uFEDE', '\uFEDF', '\uFEE0' } }, // Lam
            { '\u0645', new[] { '\uFEE1', '\uFEE2', '\uFEE3', '\uFEE4' } }, // Meem
            { '\u0646', new[] { '\uFEE5', '\uFEE6', '\uFEE7', '\uFEE8' } }, // Noon
            { '\u0647', new[] { '\uFEE9', '\uFEEA', '\uFEEB', '\uFEEC' } }, // Heh
            { '\u0648', new[] { '\uFEED', '\uFEEE', '\uFEED', '\uFEEE' } }, // Waw
            { '\u0649', new[] { '\uFEEF', '\uFEF0', '\uFEEF', '\uFEF0' } }, // Alef Maksura
            { '\u064A', new[] { '\uFEF1', '\uFEF2', '\uFEF3', '\uFEF4' } }, // Yeh
            { '\u0640', new[] { '\u0640', '\u0640', '\u0640', '\u0640' } }  // Tatweel
        };

        private static bool ConnectsAfter(char c)
        {
            if (!ArabicForms.ContainsKey(c))
                return false;
            return c != '\u0621' && c != '\u0622' && c != '\u0623' && c != '\u0624' &&
                   c != '\u0625' && c != '\u0627' && c != '\u0629' && c != '\u062F' &&
                   c != '\u0630' && c != '\u0631' && c != '\u0632' && c != '\u0648' &&
                   c != '\u0649';
        }

        private static bool IsArabicTashkeel(char c) => c >= 0x064B && c <= 0x065F;

        /// <summary>
        /// Shapes Arabic letters into Presentation Forms-B and reverses embedded LTR runs (Latin/digits)
        /// so TMP's built-in isRightToLeftText displays connected Arabic and forward Latin/numbers.
        /// </summary>
        public static string ShapeArabicForTmpRtl(string input)
        {
            if (string.IsNullOrEmpty(input))
                return string.Empty;

            var sb = new StringBuilder(input.Length);
            int len = input.Length;

            for (int i = 0; i < len; i++)
            {
                char curr = input[i];
                if (IsArabicTashkeel(curr))
                    continue;

                // Reverse contiguous LTR runs (Latin letters, digits, Arabic-Indic numerals) so TMP's RTL reversal restores them
                if (IsLtrRunStart(curr))
                {
                    int start = i;
                    int end = i + 1;
                    while (end < len && IsLtrRunBody(input[end], end + 1 < len && IsLtrRunStart(input[end + 1])))
                        end++;

                    for (int k = end - 1; k >= start; k--)
                        sb.Append(input[k]);

                    i = end - 1;
                    continue;
                }

                // Handle Lam-Alef ligatures
                if (curr == '\u0644' && i + 1 < len)
                {
                    char next = input[i + 1];
                    char ligIso = '\0', ligFin = '\0';
                    if (next == '\u0622') { ligIso = '\uFEF5'; ligFin = '\uFEF6'; }
                    else if (next == '\u0623') { ligIso = '\uFEF7'; ligFin = '\uFEF8'; }
                    else if (next == '\u0625') { ligIso = '\uFEF9'; ligFin = '\uFEFA'; }
                    else if (next == '\u0627') { ligIso = '\uFEFB'; ligFin = '\uFEFC'; }

                    if (ligIso != '\0')
                    {
                        bool prevConnects = HasPrevConnectingChar(input, i);
                        sb.Append(prevConnects ? ligFin : ligIso);
                        i++;
                        continue;
                    }
                }

                if (!ArabicForms.TryGetValue(curr, out char[] forms))
                {
                    sb.Append(MirrorBracket(curr));
                    continue;
                }

                bool connectPrev = HasPrevConnectingChar(input, i);
                bool connectNext = ConnectsAfter(curr) && HasNextArabicChar(input, i);

                int formIndex = (connectPrev, connectNext) switch
                {
                    (false, false) => 0, // isolated
                    (true, false) => 1,  // final
                    (false, true) => 2,  // initial
                    (true, true) => 3    // medial
                };

                sb.Append(forms[formIndex]);
            }

            return sb.ToString();
        }

        private static bool IsLtrRunStart(char c)
        {
            return (c >= 'A' && c <= 'Z') ||
                   (c >= 'a' && c <= 'z') ||
                   (c >= '0' && c <= '9') ||
                   (c >= '\u0660' && c <= '\u0669');
        }

        private static bool IsLtrRunBody(char c, bool nextIsLtr)
        {
            if (IsLtrRunStart(c))
                return true;
            if (nextIsLtr && (c == ' ' || c == '-' || c == '.' || c == '/' || c == '_'))
                return true;
            return false;
        }

        private static char MirrorBracket(char c)
        {
            return c switch
            {
                '(' => ')',
                ')' => '(',
                '[' => ']',
                ']' => '[',
                '<' => '>',
                '>' => '<',
                _ => c
            };
        }

        private static bool HasPrevConnectingChar(string s, int index)
        {
            for (int j = index - 1; j >= 0; j--)
            {
                if (IsArabicTashkeel(s[j]))
                    continue;
                return ConnectsAfter(s[j]);
            }
            return false;
        }

        private static bool HasNextArabicChar(string s, int index)
        {
            for (int j = index + 1; j < s.Length; j++)
            {
                if (IsArabicTashkeel(s[j]))
                    continue;
                return ArabicForms.ContainsKey(s[j]);
            }
            return false;
        }
    }
}
