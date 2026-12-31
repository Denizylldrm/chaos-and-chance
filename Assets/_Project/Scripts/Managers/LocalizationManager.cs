using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using TMPro;

public static partial class LocalizationManager
{
    public static readonly string[] SupportedLanguages =
    {
        "TR", "EN", "IT", "FR", "DE", "GR",
        "RU", "ZH_CN", "ZH_TW", "ES", "PT", "JA", "KO"
    };

    public static string CurrentLanguage = "TR";
    public static Action OnLanguageChanged;

    private static readonly Dictionary<string, string> dictionary = new Dictionary<string, string>();
    private static readonly Dictionary<string, string> englishFallbackDictionary = new Dictionary<string, string>();
    private static bool isInitialized = false;
    private static bool fallbackFontsInitialized = false;
    private static readonly List<TMP_FontAsset> runtimeFallbackFonts = new List<TMP_FontAsset>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Init()
    {
        if (isInitialized) return;
        isInitialized = true;

        if (Application.isPlaying)
        {
            EnsureGlobalTMPFallbackFonts();
        }

        if (PlayerPrefs.HasKey("SelectedLanguage"))
        {
            CurrentLanguage = PlayerPrefs.GetString("SelectedLanguage", "TR");
            if (Array.IndexOf(SupportedLanguages, CurrentLanguage) < 0)
                CurrentLanguage = "TR";
        }
        else
        {
            CurrentLanguage = DetectSystemLanguage();
            if (Application.isPlaying)
            {
                PlayerPrefs.SetString("SelectedLanguage", CurrentLanguage);
            }
        }

        LoadLanguage(CurrentLanguage);
    }

    public static void EnsureGlobalTMPFallbackFonts()
    {
        if (fallbackFontsInitialized || !Application.isPlaying) return;
        fallbackFontsInitialized = true;

        try
        {
            // 1. Yunanca (GR), Rusça (RU) ve Tüm Avrupa Dilleri İçin Geniş Kapsamlı Sistem Fontları (Arial, Segoe UI, Tahoma)
            // 2. Çince (ZH_CN, ZH_TW), Japonca (JA) ve Korece (KO) İçin CJK Fontları
            string[] targetFilePrefixes =
            {
                "arial", "segoeui", "tahoma", "calibri", "verdana",
                "msyh", "msjh", "simsun", "simhei", "deng",
                "malgun", "msgothic", "yugoth", "meiryo", "gulim",
                "pingfang", "hiragino", "applesdgothic", "notosans"
            };

            string[] osFontPaths = Font.GetPathsToOSFonts();
            HashSet<string> addedCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var attemptedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var registeredFamilies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string prefix in targetFilePrefixes)
            {
                for (int i = 0; i < osFontPaths.Length; i++)
                {
                    string path = osFontPaths[i];
                    if (string.IsNullOrEmpty(path)) continue;

                    string fileName = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                    if (fileName.StartsWith(prefix) && !fileName.EndsWith("bd") && !fileName.EndsWith("bi") && !fileName.EndsWith("i") && !fileName.EndsWith("l"))
                    {
                        if (addedCategories.Contains(prefix)) break;

                        if (!File.Exists(path) || !attemptedPaths.Add(path)) continue;
                        TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(
                            path, 0, 36, 4, GlyphRenderMode.SDFAA, 1024, 1024);
                        if (TryRegisterDynamicFallbackFont(font, $"Fallback_File_{fileName}"))
                        {
                            addedCategories.Add(prefix);
                            registeredFamilies.Add(font.faceInfo.familyName);
                            break;
                        }
                    }
                }
            }

            string[] osKeywords =
            {
                "Arial", "Segoe UI", "Tahoma",
                "Microsoft YaHei", "Microsoft JhengHei", "SimSun", "SimHei",
                "Malgun Gothic", "Yu Gothic", "MS Gothic", "Meiryo",
                "PingFang", "Hiragino Sans", "Apple SD Gothic"
            };

            string[] installedNames = Font.GetOSInstalledFontNames();
            var attemptedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string keyword in osKeywords)
            {
                for (int i = 0; i < installedNames.Length; i++)
                {
                    string inst = installedNames[i];
                    if (string.IsNullOrEmpty(inst)) continue;

                    if (inst.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 &&
                        inst.IndexOf("Bold", StringComparison.OrdinalIgnoreCase) < 0 &&
                        inst.IndexOf("Italic", StringComparison.OrdinalIgnoreCase) < 0 &&
                        inst.IndexOf("Kalın", StringComparison.OrdinalIgnoreCase) < 0 &&
                        inst.IndexOf("Light", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        if (registeredFamilies.Contains(inst)) break;
                        if (!attemptedNames.Add(inst)) continue;
                        TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(inst, "Regular", 36);
                        if (TryRegisterDynamicFallbackFont(font, $"Fallback_OS_{keyword}"))
                        {
                            registeredFamilies.Add(font.faceInfo.familyName);
                            break;
                        }
                    }
                }
            }

            // Unity'nin kendi içindeki LiberationSans fontunu da en üst sıraya yedek olarak bağla (Yunanca/Kiril desteği vardır)
            TMP_FontAsset libSans = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
            if (libSans != null && !runtimeFallbackFonts.Contains(libSans))
            {
                runtimeFallbackFonts.Insert(0, libSans);
                if (TMP_Settings.fallbackFontAssets != null && !TMP_Settings.fallbackFontAssets.Contains(libSans))
                    TMP_Settings.fallbackFontAssets.Insert(0, libSans);
            }
        }
        catch { }
    }

    private static bool TryRegisterDynamicFallbackFont(TMP_FontAsset tmpFallback, string assetName)
    {
        if (tmpFallback == null) return false;

        try
        {
            tmpFallback.name = assetName;
            tmpFallback.isMultiAtlasTexturesEnabled = true;
            tmpFallback.TryAddCharacters("ΑΒΓΔΕΖΗΘΙΚΛΜΝΞΟΠΡΣΤΥΦΧΨΩαβγδεζηθικλμνξοπρστυφχψωАБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя简体中文繁體中文日本語한국어语言語言言語언어返回設定设置설정");

            runtimeFallbackFonts.Add(tmpFallback);

            if (TMP_Settings.fallbackFontAssets != null && !TMP_Settings.fallbackFontAssets.Contains(tmpFallback))
            {
                TMP_Settings.fallbackFontAssets.Add(tmpFallback);
            }

            TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
            if (defaultFont != null)
            {
                if (defaultFont.fallbackFontAssetTable == null)
                    defaultFont.fallbackFontAssetTable = new List<TMP_FontAsset>();
                if (!defaultFont.fallbackFontAssetTable.Contains(tmpFallback))
                    defaultFont.fallbackFontAssetTable.Add(tmpFallback);
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void PrewarmCurrentLanguageCharacters()
    {
        if (!Application.isPlaying) return;
        EnsureGlobalTMPFallbackFonts();

        StringBuilder sb = new StringBuilder(4096);
        foreach (var kvp in dictionary)
        {
            if (!string.IsNullOrEmpty(kvp.Value))
                sb.Append(kvp.Value);
        }

        string allChars = sb.ToString();
        if (string.IsNullOrEmpty(allChars)) return;

        for (int i = 0; i < runtimeFallbackFonts.Count; i++)
        {
            TMP_FontAsset fb = runtimeFallbackFonts[i];
            if (fb != null && fb.atlasPopulationMode != AtlasPopulationMode.Static)
            {
                fb.TryAddCharacters(allChars, out _);
            }
        }
    }

    // Bir metnin içindeki karakterlerin mevcut font veya fallback fontlarında olup olmadığını kontrol eder
    private static bool CanRenderTextWithCurrentFonts(string text)
    {
        if (string.IsNullOrEmpty(text)) return true;

        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c <= 127 || char.IsWhiteSpace(c) || char.IsPunctuation(c) || char.IsSymbol(c)) continue;

            // Türkçe ve Batı Avrupa karakterleri zaten ana fontta veya ilk yedekte var
            if ("ÇĞİÖŞÜçğıöşüÄÖÜäöüßÁÉÍÓÚáéíóúÀÈÌÒÙàèìòùÂÊÎÔÛâêîôûÃÕãõÑñ".IndexOf(c) >= 0)
                continue;

            bool foundInAny = false;
            TMP_FontAsset defFont = TMP_Settings.defaultFontAsset;
            if (defFont != null && defFont.HasCharacter(c, true, true))
            {
                foundInAny = true;
            }
            else
            {
                for (int f = 0; f < runtimeFallbackFonts.Count; f++)
                {
                    TMP_FontAsset fb = runtimeFallbackFonts[f];
                    if (fb == null) continue;
                    if (fb.atlasPopulationMode != AtlasPopulationMode.Static)
                    {
                        fb.TryAddCharacters(c.ToString(), out _);
                    }
                    if (fb.HasCharacter(c, false, true))
                    {
                        foundInAny = true;
                        break;
                    }
                }
            }

            if (!foundInAny) return false;
        }
        return true;
    }

    public static void EnsureFontSupportForText(TMP_Text textComponent)
    {
        if (textComponent == null) return;

        TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
        if (defaultFont != null && textComponent.font != defaultFont)
        {
            if (textComponent.font == null || textComponent.font.name.Contains("LiberationSans"))
            {
                textComponent.font = defaultFont;
            }
        }

        if (!Application.isPlaying) return;
        EnsureGlobalTMPFallbackFonts();

        TMP_FontAsset font = textComponent.font;
        if (font != null && runtimeFallbackFonts.Count > 0)
        {
            if (font.fallbackFontAssetTable == null)
                font.fallbackFontAssetTable = new List<TMP_FontAsset>();

            bool addedAny = false;
            for (int i = 0; i < runtimeFallbackFonts.Count; i++)
            {
                TMP_FontAsset fb = runtimeFallbackFonts[i];
                if (fb != null && fb != font && !font.fallbackFontAssetTable.Contains(fb))
                {
                    font.fallbackFontAssetTable.Add(fb);
                    addedAny = true;
                }
            }

            if (addedAny)
            {
                textComponent.SetAllDirty();
            }
        }
    }

    private static void RefreshAllSceneTMPFonts()
    {
        if (!Application.isPlaying) return;

        TMP_Text[] allTexts = UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (TMP_Text t in allTexts)
        {
            if (t == null) continue;
            EnsureFontSupportForText(t);

            LocalizedText loc = t.GetComponent<LocalizedText>();
            if (loc != null)
            {
                loc.UpdateText();
            }

            if (t.text == Get("LANG_NAME"))
            {
                t.textWrappingMode = TextWrappingModes.NoWrap;
            }

            t.SetAllDirty();
            if (t.gameObject.activeInHierarchy)
            {
                t.ForceMeshUpdate();
            }
        }
    }

    public static string ToUpperLocalized(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        if (CurrentLanguage == "TR")
            return text.ToUpper(new System.Globalization.CultureInfo("tr-TR"));
        return text.ToUpperInvariant();
    }

    public static void SetLanguage(string langCode)
    {
        if (string.IsNullOrEmpty(langCode)) return;

        CurrentLanguage = langCode.ToUpperInvariant();
        if (Array.IndexOf(SupportedLanguages, CurrentLanguage) < 0)
            CurrentLanguage = "EN";

        PlayerPrefs.SetString("SelectedLanguage", CurrentLanguage);
        PlayerPrefs.Save();

        LoadLanguage(CurrentLanguage);
        OnLanguageChanged?.Invoke();
        RefreshAllSceneTMPFonts();
    }

    public static void NextLanguage()
    {
        Init();
        int currentIndex = Array.IndexOf(SupportedLanguages, CurrentLanguage);
        if (currentIndex < 0) currentIndex = 0;

        int nextIndex = (currentIndex + 1) % SupportedLanguages.Length;
        SetLanguage(SupportedLanguages[nextIndex]);
    }

    public static void PreviousLanguage()
    {
        Init();
        int currentIndex = Array.IndexOf(SupportedLanguages, CurrentLanguage);
        if (currentIndex < 0) currentIndex = 0;

        int prevIndex = (currentIndex - 1 + SupportedLanguages.Length) % SupportedLanguages.Length;
        SetLanguage(SupportedLanguages[prevIndex]);
    }

    public static void ToggleLanguage() => NextLanguage();

    private static string DetectSystemLanguage()
    {
        return Application.systemLanguage switch
        {
            SystemLanguage.Turkish => "TR",
            SystemLanguage.Italian => "IT",
            SystemLanguage.French => "FR",
            SystemLanguage.German => "DE",
            SystemLanguage.Greek => "GR",
            SystemLanguage.Russian => "RU",
            SystemLanguage.ChineseSimplified => "ZH_CN",
            SystemLanguage.Chinese => "ZH_CN",
            SystemLanguage.ChineseTraditional => "ZH_TW",
            SystemLanguage.Spanish => "ES",
            SystemLanguage.Portuguese => "PT",
            SystemLanguage.Japanese => "JA",
            SystemLanguage.Korean => "KO",
            _ => "EN"
        };
    }

    private static void LoadLanguage(string langCode)
    {
        dictionary.Clear();
        englishFallbackDictionary.Clear();

        FillLanguageData("EN");
        foreach (var kvp in dictionary)
        {
            englishFallbackDictionary[kvp.Key] = kvp.Value;
        }

        if (langCode != "EN")
        {
            FillLanguageData(langCode);
        }

        PrewarmCurrentLanguageCharacters();
    }

    private static void Reg(
        string activeLang, string key,
        string tr, string en, string it, string fr, string de, string gr,
        string ru, string zhCn, string zhTw, string es, string pt, string ja, string ko)
    {
        dictionary[key] = activeLang switch
        {
            "TR" => tr,
            "IT" => it,
            "FR" => fr,
            "DE" => de,
            "GR" => gr,
            "RU" => ru,
            "ZH_CN" => zhCn,
            "ZH_TW" => zhTw,
            "ES" => es,
            "PT" => pt,
            "JA" => ja,
            "KO" => ko,
            _ => en
        };
    }

    private static void FillLanguageData(string l)
    {
        FillAchievementLanguageData(l);
        Reg(l, "PASSIVE_ARCH",
            "Pasif: +%25 Altın Kazancı, +4m Mıknatıs ve +15 Şans", "Passive: +25% Gold Gain, +4m Magnet & +15 Luck", "Passiva: +25% Oro, +4m Magnete e +15 Fortuna", "Passif : +25% Or, +4m Aimant et +15 Chance", "Passiv: +25% Gold, +4m Magnet & +15 Glück", "Παθητικό: +25% Χρυσός, +4m Μαγνήτης & +15 Τύχη",
            "Пассив: +25% Золота, +4м Магнит и +15 Удачи", "被动：+25% 金币获取，+4米磁铁 & +15 幸运", "被動：+25% 金幣獲取，+4米磁鐵 & +15 幸運", "Pasiva: +25% Oro, +4m Imán y +15 Suerte", "Passiva: +25% Ouro, +4m Ímã e +15 Sorte", "パッシブ: ゴールド+25%、磁力+4m、運+15", "패시브: 골드 획득 +25%, 자석 +4m & 행운 +15");
        Reg(l, "PASSIVE_ARCHER",
            "Pasif: +%20 Kritik Şansı ve +1 Ok Sekmesi", "Passive: +20% Crit Chance & +1 Arrow Ricochet", "Passiva: +20% Critico e +1 Rimbalzo Freccia", "Passif : +20% Critique et +1 Ricochet", "Passiv: +20% Krit-Chance & +1 Pfeil-Abpraller", "Παθητικό: +20% Κρίσιμο & +1 Αναπήδηση",
            "Пассив: +20% Шанс крита и +1 Рикошет стрел", "被动：+20% 暴击率 & +1 箭矢弹射", "被動：+20% 暴擊率 & +1 箭矢彈射", "Pasiva: +20% Crítico y +1 Rebote de Flecha", "Passiva: +20% Crítico e +1 Ricochete", "パッシブ: 会心率+20% & 矢の跳弾+1", "패시브: 치명타 확률 +20% & 화살 도탄 +1");
        Reg(l, "PASSIVE_FAST",
            "Pasif: +1 Havada Zıplama (Çift Zıplama) ve +%15 Atak Hızı", "Passive: +1 Air Jump (Double Jump) & +15% Attack Speed", "Passiva: +1 Salto in Aria e +15% Vel. Attacco", "Passif : +1 Saut Aérien et +15% Vit. d'Attaque", "Passiv: +1 Luftsprung & +15% Angriffstempo", "Παθητικό: +1 Άλμα Αέρα & +15% Ταχ. Επίθεσης",
            "Пассив: +1 Прыжок в воздухе и +15% Скор. атаки", "被动：+1 空中跳跃（二段跳）& +15% 攻速", "被動：+1 空中跳躍（二段跳）& +15% 攻速", "Pasiva: +1 Salto Aéreo y +15% Vel. Ataque", "Passiva: +1 Salto no Ar e +15% Vel. Ataque", "パッシブ: 空中ジャンプ+1 & 攻撃速度+15%", "패시브: 공중 점프 +1 (이단 점프) & 공격 속도 +15%");
        Reg(l, "PASSIVE_TANK",
            "Pasif: +35 Başlangıç Zırhı ve +%5 Can Çalma", "Passive: +35 Starting Armor & +5% Life Steal", "Passiva: +35 Armatura Iniziale e +5% Rubavita", "Passif : +35 Armure et +5% Vol de Vie", "Passiv: +35 Start-Rüstung & +5% Lebensraub", "Παθητικό: +35 Πανοπλία & +5% Αρπαγή Ζωής",
            "Пассив: +35 Брони и +5% Вампиризма", "被动：+35 初始护甲 & +5% 生命偷取", "被動：+35 初始護甲 & +5% 生命偷取", "Pasiva: +35 Armadura Inicial y +5% Robo de Vida", "Passiva: +35 Armadura Inicial e +5% Roubo de Vida", "パッシブ: 初期アーマー+35 & HP吸収+5%", "패시브: 초기 방어력 +35 & 생명력 흡수 +5%");
        Reg(l, "PASSIVE_DIVER",
            "Pasif: +20 Zırh, +%35 Elit/Boss Hasarı ve +%25 Büyük Zıpkın", "Passive: +20 Armor, +35% Elite/Boss Dmg & +25% Projectile Size", "Passiva: +20 Armatura, +35% Danno Elite e +25% Dim. Colpo", "Passif : +20 Armure, +35% Dégâts Élite et +25% Taille", "Passiv: +20 Rüstung, +35% Elite-Schaden & +25% Größe", "Παθητικό: +20 Πανοπλία, +35% Ζημιά Ελίτ & +25% Μέγεθος",
            "Пассив: +20 Брони, +35% Урон элите и +25% Размер снаряда", "被动：+20 护甲，+35% 精英伤害 & +25% 弹体大小", "被動：+20 護甲，+35% 精英傷害 & +25% 彈體大小", "Pasiva: +20 Armadura, +35% Daño Élite y +25% Tamaño", "Passiva: +20 Armadura, +35% Dano Elite e +25% Tamanho", "パッシブ: アーマー+20、エリート威力+35%、弾サイズ+25%", "패시브: 방어력 +20, 엘리트 피해 +35% & 발사체 크기 +25%");
        Reg(l, "PASSIVE_MAGE",
            "Pasif: Doğuştan 2'li Büyü Atışı ve +1 Mermi Sekmesi", "Passive: Innate Dual Spell Shot (+1 Projectile) & +1 Ricochet", "Passiva: Doppio Colpo Magico Iniziale e +1 Rimbalzo", "Passif : Double Tir Magique Inné et +1 Ricochet", "Passiv: Doppelter Zauberschuss & +1 Abpraller", "Παθητικό: Διπλή Μαγεία & +1 Αναπήδηση",
            "Пассив: Двойной магический выстрел и +1 Рикошет", "被动：初始双重法术发射 & +1 弹射", "被動：初始雙重法術發射 & +1 彈射", "Pasiva: Disparo Mágico Doble y +1 Rebote", "Passiva: Disparo Mágico Duplo e +1 Ricochete", "パッシブ: 初期2連魔法弾 & 跳弾+1", "패시브: 기본 2연발 마법 공격 & 도탄 +1");
        Reg(l, "PASSIVE_SOLDIER",
            "Pasif: Ağır Keskin Nişancı (+%15 Kritik Şansı ve x2.0 Kritik Hasar)", "Passive: Heavy Sniper (+15% Crit Chance & x2.0 Crit Damage)", "Passiva: Cecchino Pesante (+15% Critico e Danno Critico x2.0)", "Passif : Sniper Lourd (+15% Critique et Dégâts Crit. x2.0)", "Passiv: Scharfschütze (+15% Krit-Chance & x2.0 Krit-Schaden)", "Παθητικό: Ελεύθερος Σκοπευτής (+15% Κρίσιμο & x2.0 Ζημιά)",
            "Пассив: Тяжелый снайпер (+15% Шанс крита и x2.0 Крит. урон)", "被动：重型狙击（+15% 暴击率 & x2.0 暴击伤害）", "被動：重型狙擊（+15% 暴擊率 & x2.0 暴擊傷害）", "Pasiva: Francotirador (+15% Crítico y Daño Crítico x2.0)", "Passiva: Sniper Pesado (+15% Crítico e Dano Crítico x2.0)", "パッシブ: 重狙撃兵 (会心率+15% & 会心威力x2.0)", "패시브: 중장비 저격수 (치명타 확률 +15% & 치명타 피해 x2.0)");

        Reg(l, "LANG_NAME",
            "TÜRKÇE", "ENGLISH", "ITALIANO", "FRANÇAIS", "DEUTSCH", "ΕΛΛΗΝΙΚΑ (GREEK)",
            "РУССКИЙ (RUSSIAN)", "简体中文 (CHINESE)", "繁體中文 (TRAD. CHINESE)", "ESPAÑOL", "PORTUGUÊS", "日本語 (JAPANESE)", "한국어 (KOREAN)");

        // Kalıcı Ruh (Meta-Progression) Anahtarları
        Reg(l, "UI_SOUL_HEADER",
            "RUH: {0}", "SOULS: {0}", "ANIME: {0}", "ÂMES : {0}", "SEELEN: {0}", "ΨΥΧΕΣ: {0}",
            "ДУШИ: {0}", "灵魂: {0}", "靈魂: {0}", "ALMAS: {0}", "ALMAS: {0}", "ソウル: {0}", "영혼: {0}");
        Reg(l, "BTN_UPGRADE_CHAR",
            "GELİŞTİR ({0} RUH)", "UPGRADE ({0} SOULS)", "POTENZIA ({0} ANIME)", "AMÉLIORER ({0} ÂMES)", "AUFWERTEN ({0} SEELEN)", "ΑΝΑΒΑΘΜΙΣΗ ({0})",
            "УЛУЧШИТЬ ({0} ДУШ)", "升级 ({0} 灵魂)", "升級 ({0} 靈魂)", "MEJORAR ({0} ALMAS)", "MELHORAR ({0} ALMAS)", "強化 ({0} ソウル)", "강화 ({0} 영혼)");
        Reg(l, "BTN_UPGRADE_MAX",
            "MAKS. SEVİYE", "MAX LEVEL", "LIV. MASSIMO", "NIVEAU MAX", "MAX. STUFE", "ΜΕΓ. ΕΠΙΠΕΔΟ",
            "МАКС. УРОВЕНЬ", "已满级", "已滿級", "NIVEL MÁX.", "NÍVEL MÁX.", "最大レベル", "최대 레벨");
        Reg(l, "CHAR_MASTERY_TIER",
            "RUH SEVİYESİ: {0} / {1}", "SOUL TIER: {0} / {1}", "GRADO ANIMA: {0} / {1}", "RANG D'ÂME : {0} / {1}", "SEELENSTUFE: {0} / {1}", "ΕΠΙΠΕΔΟ ΨΥΧΗΣ: {0} / {1}",
            "УРОВЕНЬ ДУШИ: {0} / {1}", "灵魂阶级: {0} / {1}", "靈魂階級: {0} / {1}", "NIVEL DE ALMA: {0} / {1}", "NÍVEL DE ALMA: {0} / {1}", "ソウルランク: {0} / {1}", "영혼 등급: {0} / {1}");
        Reg(l, "UI_SOULS_EARNED_MATCH",
            "Kazanılan Kalıcı Ruh: <color=#7CE8FF>+{0}</color> <size=82%>(Boss: +{1} | Altın Dönüşümü: +{2})</size>",
            "Permanent Souls Earned: <color=#7CE8FF>+{0}</color> <size=82%>(Boss: +{1} | Gold Conv: +{2})</size>",
            "Anime Permanenti: <color=#7CE8FF>+{0}</color> <size=82%>(Boss: +{1} | Oro: +{2})</size>",
            "Âmes Permanentes : <color=#7CE8FF>+{0}</color> <size=82%>(Boss : +{1} | Or : +{2})</size>",
            "Erhaltene Seelen: <color=#7CE8FF>+{0}</color> <size=82%>(Boss: +{1} | Gold: +{2})</size>",
            "Ψυχές: <color=#7CE8FF>+{0}</color> <size=82%>(Boss: +{1} | Χρυσός: +{2})</size>",
            "Получено душ: <color=#7CE8FF>+{0}</color> <size=82%>(Босс: +{1} | Золото: +{2})</size>",
            "获得永久灵魂: <color=#7CE8FF>+{0}</color> <size=82%>(首领: +{1} | 金币转化: +{2})</size>",
            "獲得永久靈魂: <color=#7CE8FF>+{0}</color> <size=82%>(首領: +{1} | 金幣轉化: +{2})</size>",
            "Almas Ganadas: <color=#7CE8FF>+{0}</color> <size=82%>(Jefe: +{1} | Oro: +{2})</size>",
            "Almas Ganhas: <color=#7CE8FF>+{0}</color> <size=82%>(Chefe: +{1} | Ouro: +{2})</size>",
            "獲得ソウル: <color=#7CE8FF>+{0}</color> <size=82%>(ボス: +{1} | ゴールド換算: +{2})</size>",
            "획득한 영혼: <color=#7CE8FF>+{0}</color> <size=82%>(보스: +{1} | 골드 환산: +{2})</size>");

        Reg(l, "BTN_SETTINGS",
            "AYARLAR", "SETTINGS", "IMPOSTAZIONI", "PARAMÈTRES", "EINSTELLUNGEN", "ΡΥΘΜΙΣΕΙΣ",
            "НАСТРОЙКИ", "设置", "設定", "AJUSTES", "CONFIGURAÇÕES", "設定", "설정");
        Reg(l, "LBL_LANGUAGE",
            "DİL", "LANGUAGE", "LINGUA", "LANGUE", "SPRACHE", "ΓΛΩΣΣΑ",
            "ЯЗЫК", "语言", "語言", "IDIOMA", "IDIOMA", "言語", "언어");

        Reg(l, "BTN_SINGLEPLAYER",
            "TEK OYUNCULU", "SINGLEPLAYER", "GIOCATORE SINGOLO", "SOLO", "EINZELSPIELER", "ΕΝΑΣ ΠΑΙΚΤΗΣ",
            "ОДИНОЧНАЯ ИГРА", "单人游戏", "單人遊戲", "UN JUGADOR", "UM JOGADOR", "シングルプレイ", "싱글 플레이");
        Reg(l, "BTN_MULTIPLAYER",
            "ÇOK OYUNCULU", "MULTIPLAYER", "MULTIGIOCATORE", "MULTIJOUEUR", "MEHRSPIELER", "ΠΟΛΛΟΙ ΠΑΙΚΤΕΣ",
            "МУЛЬТИПЛЕЕР", "多人游戏", "多人遊戲", "MULTIJUGADOR", "MULTIJOGADOR", "マルチプレイ", "멀티 플레이");
        Reg(l, "BTN_QUIT",
            "ÇIKIŞ", "QUIT", "ESCI", "QUITTER", "BEENDEN", "ΕΞΟΔΟΣ",
            "ВЫХОД", "退出", "退出", "SALIR", "SAIR", "終了", "종료");
        Reg(l, "BTN_2PLAYERS",
            "2 Kişi", "2 Players", "2 Giocatori", "2 Joueurs", "2 Spieler", "2 Παίκτες",
            "2 Игрока", "2人", "2人", "2 Jugadores", "2 Jogadores", "2人", "2인");
        Reg(l, "BTN_3PLAYERS",
            "3 Kişi", "3 Players", "3 Giocatori", "3 Joueurs", "3 Spieler", "3 Παίκτες",
            "3 Игрока", "3人", "3人", "3 Jugadores", "3 Jogadores", "3人", "3인");
        Reg(l, "BTN_4PLAYERS",
            "4 Kişi", "4 Players", "4 Giocatori", "4 Joueurs", "4 Spieler", "4 Παίκτες",
            "4 Игрока", "4人", "4人", "4 Jugadores", "4 Jogadores", "4人", "4인");
        Reg(l, "BTN_PRIVACY",
            "GİZLİLİK", "PRIVACY", "PRIVACY", "CONFIDENTIALITÉ", "PRIVATSPHÄRE", "ΑΠΟΡΡΗΤΟ",
            "ПРИВАТНОСТЬ", "隐私", "隱私", "PRIVACIDAD", "PRIVACIDADE", "プライバシー", "공개 설정");
        Reg(l, "BTN_INVITE",
            "+ Arkadaş Davet Et", "+ Invite Friend", "+ Invita Amico", "+ Inviter un Ami", "+ Freund Einladen", "+ Πρόσκληση Φίλου",
            "+ Пригласить друга", "+ 邀请好友", "+ 邀請好友", "+ Invitar Amigo", "+ Convidar Amigo", "+ フレンド招待", "+ 친구 초대");
        Reg(l, "BTN_READY",
            "HAZIR OL", "READY UP", "PRONTO", "PRÊT", "BEREIT", "ΕΤΟΙΜΟΣ",
            "ГОТОВ", "准备", "準備", "LISTO", "PRONTO", "準備完了", "준비");
        Reg(l, "BTN_READY_CANCEL",
            "İPTAL", "CANCEL", "ANNULLA", "ANNULER", "ABBRECHEN", "ΑΚΥΡΩΣΗ",
            "ОТМЕНА", "取消", "取消", "CANCELAR", "CANCELAR", "キャンセル", "취소");
        Reg(l, "LBL_SLOT_READY",
            "HAZIR", "READY", "PRONTO", "PRÊT", "BEREIT", "ΕΤΟΙΜΟΣ",
            "ГОТОВ", "已准备", "已準備", "LISTO", "PRONTO", "準備OK", "준비 완료");
        Reg(l, "BTN_START_GAME",
            "OYUNU BAŞLAT", "START GAME", "AVVIA PARTITA", "LANCER LA PARTIE", "SPIEL STARTEN", "ΕΝΑΡΞΗ ΠΑΙΧΝΙΔΙΟΥ",
            "НАЧАТЬ ИГРУ", "开始游戏", "開始遊戲", "INICIAR PARTIDA", "INICIAR JOGO", "ゲーム開始", "게임 시작");
        Reg(l, "BTN_BACK",
            "GERİ DÖN", "BACK", "INDIETRO", "RETOUR", "ZURÜCK", "ΠΙΣΩ",
            "НАЗАД", "返回", "返回", "VOLVER", "VOLTAR", "戻る", "뒤로");
        Reg(l, "BTN_CHAR_FAST",
            "HIZLI SEÇ", "SELECT FAST", "SCEGLI VELOCE", "CHOISIR RAPIDE", "SCHNELL WÄHLEN", "ΕΠΙΛΟΓΗ ΓΡΗΓΟΡΟΥ",
            "БЫСТРЫЙ", "选择敏捷", "選擇敏捷", "ELEGIR RÁPIDO", "ESCOLHER RÁPIDO", "スピード選択", "스피드 선택");
        Reg(l, "BTN_CHAR_TANK",
            "TANK SEÇ", "SELECT TANK", "SCEGLI TANK", "CHOISIR TANK", "TANK WÄHLEN", "ΕΠΙΛΟΓΗ ΤΑΝΚ",
            "ТАНК", "选择坦克", "選擇坦克", "ELEGIR TANQUE", "ESCOLHER TANQUE", "タンク選択", "탱크 선택");
        Reg(l, "BTN_CONFIRM_CHAR",
            "SEÇ", "SELECT", "SCEGLI", "CHOISIR", "WÄHLEN", "ΕΠΙΛΟΓΗ",
            "ВЫБРАТЬ", "选择", "選擇", "ELEGIR", "ESCOLHER", "選択", "선택");
        Reg(l, "BTN_CLOSE_PREVIEW",
            "KAPAT", "CLOSE", "CHIUDI", "FERMER", "SCHLIESSEN", "ΚΛΕΙΣΙΜΟ",
            "ЗАКРЫТЬ", "关闭", "關閉", "CERRAR", "FECHAR", "閉じる", "닫기");

        Reg(l, "MP_CREATE_ROOM",
            "ODA KUR", "CREATE ROOM", "CREA STANZA", "CRÉER SALON", "RAUM ERSTELLEN", "ΔΗΜΙΟΥΡΡΙΑ ΔΩΜΑΤΙΟΥ",
            "СОЗДАТЬ КОМНАТУ", "创建房间", "建立房間", "CREAR SALA", "CRIAR SALA", "ルーム作成", "방 만들기");
        Reg(l, "MP_FIND_ROOM",
            "ODA BUL", "FIND ROOM", "TROVA STANZA", "TROUVER SALON", "RAUM SUCHEN", "ΕΥΡΕΣΗ ΔΩΜΑΤΙΟΥ",
            "НАЙТИ КОМНАТУ", "查找房间", "尋找房間", "BUSCAR SALA", "ENCONTRAR SALA", "ルーム検索", "방 찾기");
        Reg(l, "MP_ROOM_SETTINGS",
            "ODA AYARLARI", "ROOM SETTINGS", "IMPOSTAZIONI STANZA", "OPTIONS DU SALON", "RAUM-OPTIONEN", "ΡΥΘΜΙΣΕΙΣ ΔΩΜΑΤΙΟΥ",
            "НАСТРОЙКИ КОМНАТЫ", "房间设置", "房間設定", "AJUSTES DE SALA", "OPÇÕES DA SALA", "ルーム設定", "방 설정");
        Reg(l, "MP_CAPACITY_LABEL",
            "Kişi Sayısı:", "Player Count:", "Numero Giocatori:", "Nombre de Joueurs :", "Spieleranzahl:", "Αριθμός Παικτών:",
            "Игроки:", "玩家人数:", "玩家人數:", "Jugadores:", "Jogadores:", "プレイヤー数:", "플레이어 수:");
        Reg(l, "MP_PRIVACY_LABEL",
            "Gizlilik:", "Privacy:", "Privacy:", "Confidentialité :", "Privatsphäre:", "Απόρρητο:",
            "Приватность:", "隐私:", "隱私:", "Privacidad:", "Privacidade:", "公開設定:", "공개 설정:");
        Reg(l, "MP_CONFIRM_CONTINUE",
            "ONAYLA", "CONFIRM", "CONFERMA", "CONFIRMER", "BESTÄTIGEN", "ΕΠΙΒΕΒΑΙΩΣΗ",
            "ПОДТВЕРДИТЬ", "确认", "確認", "CONFIRMAR", "CONFIRMAR", "確認", "확인");
        Reg(l, "MP_ENTER_CODE_LABEL",
            "6 Haneli Oda Kodu:", "6-Digit Room Code:", "Codice Stanza a 6 Cifre:", "Code du Salon à 6 Chiffres :", "6-stelliger Raumcode:", "6-ψήφιος Κωδικός:",
            "6-значный код комнаты:", "6位房间代码:", "6位房間代碼:", "Código de Sala (6 dígitos):", "Código da Sala (6 dígitos):", "6桁のルームコード:", "6자리 방 코드:");
        Reg(l, "MP_JOIN_ROOM",
            "ODAYA KATIL", "JOIN ROOM", "UNISCITI", "REJOINDRE", "BEITRETEN", "ΣΥΜΜΕΤΟΧΗ",
            "ВОЙТИ", "加入房间", "加入房間", "UNIRSE", "ENTRAR", "参加する", "참가하기");
        Reg(l, "MP_ROOM_CODE_PREFIX",
            "ODA KODU: {0}", "ROOM CODE: {0}", "CODICE STANZA: {0}", "CODE SALON : {0}", "RAUMCODE: {0}", "ΚΩΔΙΚΟΣ: {0}",
            "КОД КОМНАТЫ: {0}", "房间代码: {0}", "房間代碼: {0}", "CÓDIGO: {0}", "CÓDIGO: {0}", "ルームコード: {0}", "방 코드: {0}");
        Reg(l, "MP_SHOW_CODE",
            "Kodu Göster", "Show Code", "Mostra Codice", "Afficher Code", "Code zeigen", "Εμφάνιση",
            "Показать код", "显示代码", "顯示代碼", "Mostrar Código", "Mostrar Código", "コード表示", "코드 보기");
        Reg(l, "MP_HIDE_CODE",
            "Kodu Gizle", "Hide Code", "Nascondi Codice", "Masquer Code", "Code verbergen", "Απόκρυψη",
            "Скрыть код", "隐藏代码", "隱藏代碼", "Ocultar Código", "Ocultar Código", "コード非表示", "코드 숨기기");
        Reg(l, "MP_COPY",
            "Kopyala", "Copy", "Copia", "Copier", "Kopieren", "Αντιγραφή",
            "Копировать", "复制", "複製", "Copiar", "Copiar", "コピー", "복사");
        Reg(l, "MP_COPIED",
            "Kopyalandı!", "Copied!", "Copiato!", "Copié !", "Kopiert!", "Αντιγράφηκε!",
            "Скопировано!", "已复制!", "已複製!", "¡Copiado!", "Copiado!", "コピー完了!", "복사됨!");
        Reg(l, "MP_LOBBY_SETTINGS_BTN",
            "ODA AYARLARI", "ROOM SETTINGS", "IMPOSTAZIONI STANZA", "OPTIONS DU SALON", "RAUM-OPTIONEN", "ΡΥΘΜΙΣΕΙΣ ΔΩΜΑΤΙΟΥ",
            "НАСТРОЙКИ КОМНАТЫ", "房间设置", "房間設定", "AJUSTES DE SALA", "OPÇÕES DA SALA", "ルーム設定", "방 설정");

        Reg(l, "PRIVACY_FRIENDS",
            "Sadece Arkadaşlar", "Friends Only", "Solo Amici", "Amis Seulement", "Nur Freunde", "Μόνο Φίλοι",
            "Только друзья", "仅限好友", "僅限好友", "Solo Amigos", "Apenas Amigos", "フレンドのみ", "친구만");
        Reg(l, "PRIVACY_PUBLIC",
            "Herkese Açık", "Public", "Pubblico", "Public", "Öffentlich", "Δημόσιο",
            "Публичная", "公开", "公開", "Público", "Público", "公開", "전체 공개");

        Reg(l, "CHAR_INFO_FORMAT",
            "<b>{0}</b>\n{1}\n\nCan: {2} | Hız: {3} | Zıplama: {4} | Hasar Çarpanı: x{5}",
            "<b>{0}</b>\n{1}\n\nHP: {2} | Speed: {3} | Jump: {4} | Damage Mult: x{5}",
            "<b>{0}</b>\n{1}\n\nPS: {2} | Velocità: {3} | Salto: {4} | Danno: x{5}",
            "<b>{0}</b>\n{1}\n\nPV : {2} | Vitesse : {3} | Saut : {4} | Dégâts : x{5}",
            "<b>{0}</b>\n{1}\n\nLP: {2} | Tempo: {3} | Sprung: {4} | Schaden: x{5}",
            "<b>{0}</b>\n{1}\n\nΖωή: {2} | Ταχύτητα: {3} | Άλμα: {4} | Ζημιά: x{5}",
            "<b>{0}</b>\n{1}\n\nОЗ: {2} | Скорость: {3} | Прыжок: {4} | Урон: x{5}",
            "<b>{0}</b>\n{1}\n\n生命: {2} | 速度: {3} | 跳跃: {4} | 伤害倍率: x{5}",
            "<b>{0}</b>\n{1}\n\n生命: {2} | 速度: {3} | 跳躍: {4} | 傷害倍率: x{5}",
            "<b>{0}</b>\n{1}\n\nPS: {2} | Velocidad: {3} | Salto: {4} | Daño: x{5}",
            "<b>{0}</b>\n{1}\n\nPV: {2} | Velocidade: {3} | Salto: {4} | Dano: x{5}",
            "<b>{0}</b>\n{1}\n\nHP: {2} | 速度: {3} | ジャンプ: {4} | ダメージ倍率: x{5}",
            "<b>{0}</b>\n{1}\n\n체력: {2} | 속도: {3} | 점프: {4} | 피해 배율: x{5}");

        Reg(l, "CHAR_FAST_NAME",
            "Şempanze", "Chimpanzee", "Scimpanzé", "Chimpanzé", "Schimpanse", "Χιμπατζής",
            "Шимпанзе", "黑猩猩", "黑猩猩", "Chimpancé", "Chimpanzé", "チンパンジー", "침팬지");
        Reg(l, "CHAR_FAST_DESC",
            "Çok hızlı koşar ve çeviktir.", "Runs very fast and agile.", "Corre molto veloce ed è agile.", "Court très vite et très agile.", "Läuft extrem schnell und wendig.", "Τρέχει πολύ γρήγορα και ευέλικτα.",
            "Очень быстрый и ловкий боец.", "奔跑极快且十分敏捷。", "奔跑極快且十分敏捷。", "Corre muy rápido y es muy ágil.", "Corre muito rápido e é ágil.", "非常に素早く俊敏に走る。", "매우 빠르고 민첩하게 달립니다.");

        Reg(l, "CHAR_TANK_NAME",
            "Şövalye", "Knight", "Cavaliere", "Chevalier", "Ritter", "Ιππότης",
            "Рыцарь", "骑士", "騎士", "Caballero", "Cavaleiro", "騎士", "기사");
        Reg(l, "CHAR_TANK_DESC",
            "Yavaş ama çok yüksek cana sahiptir.", "Slow movement but massive health pool.", "Lento ma con enormi punti salute.", "Lent mais possède énormément de vie.", "Langsam, aber riesiger Lebensvorrat.", "Αργός αλλά με τεράστια ζωή.",
            "Медленный, но обладает огромным запасом здоровья.", "移动较慢，但拥有极高的生命值。", "移動較慢，但擁有極高的生命值。", "Lento pero con una gran cantidad de vida.", "Lento, mas com enorme quantidade de vida.", "動きは遅いが圧倒的なHPを持つ。", "느리지만 매우 높은 체력을 보유하고 있습니다.");

        Reg(l, "CHAR_ARCH_NAME",
            "Arkeolog", "Archaeologist", "Archeologo", "Archéologue", "Archäologe", "Αρχαιολόγος",
            "Археолог", "考古学家", "考古學家", "Arqueólogo", "Arqueólogo", "考古学者", "고고학자");
        Reg(l, "CHAR_ARCH_DESC",
            "Kemik atar ve kemik kırar bir tarihçi.", "A bone-throwing, bone-breaking historian.", "Uno storico che lancia e spezza ossa.", "Un historien qui lance et brise des os.", "Ein knochenwerfender, knochenbrechender Historiker.", "Ένας ιστορικός που πετάει και σπάει κόκαλα.",
            "Историк, метающий и ломающий кости.", "投掷骨头、粉碎敌人的历史学家。", "投擲骨頭、粉碎敵人的歷史學家。", "Un historiador que lanza y rompe huesos.", "Um historiador que atira e quebra ossos.", "骨を投げ、骨を砕く歴史家。", "뼈를 던지고 부수는 역사학자입니다.");

        Reg(l, "CHAR_ARCHER_NAME",
            "Okçu", "Archer", "Arciere", "Archer", "Bogenschütze", "Τοξότης",
            "Лучник", "弓箭手", "弓箭手", "Arquero", "Arqueiro", "アーチャー", "궁수");
        Reg(l, "CHAR_ARCHER_DESC",
            "Uzak mesafeden keskin oklar fırlatır.", "Shoots deadly arrows from afar.", "Scocca frecce letali da lontano.", "Tire des flèches mortelles de loin.", "Schießt tödliche Pfeile aus der Ferne.", "Ρίχνει θανατηφόρα βέλη από μακριά.",
            "Стреляет смертоносными стрелами издалека.", "从远处发射致命箭矢。", "從遠處發射致命箭矢。", "Dispara flechas letales a distancia.", "Dispara flechas mortais à distância.", "遠距離から鋭い矢を放つ。", "원거리에서 치명적인 화살을 발사합니다.");

        Reg(l, "CHAR_DIVER_NAME",
            "Dalgıç", "Diver", "Palombaro", "Plongeur", "Taucher", "Δύτης",
            "Водолаз", "潜水员", "潛水員", "Buzo", "Mergulhador", "ダイバー", "다이버");
        Reg(l, "CHAR_DIVER_DESC",
            "Derin suların dayanıklı savaşçısı.", "Tough warrior of the deep seas.", "Resistente guerriero degli abissi.", "Guerrier robuste des profondeurs.", "Zäher Kämpfer der Tiefsee.", "Ανθεκτικός μαχητής του βυθού.",
            "Выносливый воин морских глубин.", "来自深海的坚韧战士。", "來自深海的堅韌戰士。", "Guerrero resistente de las profundidades.", "Guerreiro resistente das profundezas.", "深海のタフな戦士。", "심해의 강인한 전사입니다.");

        Reg(l, "CHAR_MAGE_NAME",
            "Sihirbaz", "Magician", "Mago", "Magicien", "Magier", "Μάγος",
            "Маг", "魔术师", "魔術師", "Mago", "Mágico", "マジシャン", "마술사");
        Reg(l, "CHAR_MAGE_DESC",
            "Keskin iskambil kartları ve illüzyonlarla düşmanları yok eder.", "Destroys enemies with sharp playing cards and illusions.", "Elimina i nemici con carte affilate e illusioni.", "Anéantit les ennemis avec des cartes et des illusions.", "Vernichtet Feinde mit scharfen Spielkarten.", "Καταστρέφει τους εχθρούς με τραπουλόχαρτα.",
            "Уничтожает врагов острыми картами.", "使用锋利的扑克牌消灭敌人。", "使用鋒利的撲克牌消滅敵人。", "Destruye a los enemigos con cartas afiladas.", "Destrói inimigos com cartas afiadas.", "鋭いトランプで敵を殲滅する。", "날카로운 카드로 적을 섬멸합니다.");
        Reg(l, "CHAR_MAGE_DESC",
            "Gizemli büyülerle düşmanları yok eder.", "Destroys enemies with arcane spells.", "Elimina i nemici con incantesimi arcani.", "Anéantit les ennemis avec des sorts.", "Vernichtet Feinde mit arkaner Magie.", "Καταστρέφει τους εχθρούς με ξόρκια.",
            "Уничтожает врагов тайной магией.", "使用奥术魔法消灭敌人。", "使用奧術魔法消滅敵人。", "Destruye a los enemigos con hechizos arcanos.", "Destrói inimigos com feitiços arcanos.", "神秘の魔法で敵を殲滅する。", "신비한 마법으로 적을 섬멸합니다.");

        Reg(l, "CHAR_SOLDIER_NAME",
            "Asker", "Soldier", "Soldato", "Soldat", "Soldat", "Στρατιώτης",
            "Солдат", "士兵", "士兵", "Soldado", "Soldado", "ソルジャー", "군인");
        Reg(l, "CHAR_SOLDIER_DESC",
            "Yüksek hızlı mermiler ateşleyen nişancı.", "Marksman firing high-velocity rounds.", "Tiratore scelto con proiettili rapidi.", "Tireur d'élite à balles rapides.", "Schütze mit Schnellfeuergeschossen.", "Σκοπευτής με σφαίρες υψηλής ταχύτητας.",
            "Стрелок, ведущий огонь скоростными пулями.", "发射高速子弹的神射手。", "發射高速子彈的神射手。", "Tirador que dispara balas de alta velocidad.", "Atirador que dispara projéteis de alta velocidade.", "高速弾を放つ熟練の射手。", "고속 탄환을 발사하는 숙련된 사수입니다.");

        Reg(l, "CHAR_DEFAULT_NAME",
            "Savaşçı", "Warrior", "Guerriero", "Guerrier", "Krieger", "Πολεμιστής",
            "Воин", "战士", "戰士", "Guerrero", "Guerreiro", "ウォリアー", "전사");

        Reg(l, "UI_PERSONAL_GOLD",
            "ALTINIM: {0}", "MY GOLD: {0}", "MIO ORO: {0}", "MON OR : {0}", "MEIN GOLD: {0}", "Ο ΧΡΥΣΟΣ ΜΟΥ: {0}",
            "МОЕ ЗОЛОТО: {0}", "我的金币: {0}", "我的金幣: {0}", "MI ORO: {0}", "MEU OURO: {0}", "所持ゴールド: {0}", "내 골드: {0}");
        Reg(l, "UI_SHARED_GOLD",
            "ORTAK KASA: {0}", "SHARED GOLD: {0}", "ORO CONDIVISO: {0}", "OR PARTAGÉ : {0}", "GETEILTES GOLD: {0}", "ΚΟΙΝΟΧΡΗΣΤΟΣ ΧΡΥΣΟΣ: {0}",
            "ОБЩЕЕ ЗОЛОТО: {0}", "共享金币: {0}", "共享金幣: {0}", "ORO COMPARTIDO: {0}", "OURO COMPARTILHADO: {0}", "共有ゴールド: {0}", "공유 골드: {0}");
        Reg(l, "BOSS_DEFEATED",
            "BOSS YENİLDİ", "BOSS DEFEATED", "BOSS SCONFITTO", "BOSS VAINCU", "BOSS BESIEGT", "ΤΟ ΑΦΕΝΤΙΚΟ ΝΙΚΗΘΗΚΕ", "БОСС ПОБЕЖДЁН", "首领已击败", "首領已擊敗", "JEFE DERROTADO", "CHEFE DERROTADO", "ボス撃破", "보스 처치");
        Reg(l, "BOSS_SOULS",
            "Kalıcı Ruh", "Permanent Souls", "Anime permanenti", "Âmes permanentes", "Dauerhafte Seelen", "Μόνιμες ψυχές", "Постоянные души", "永久灵魂", "永久靈魂", "Almas permanentes", "Almas permanentes", "永続の魂", "영구 영혼");
        Reg(l, "SLOT_BattleFury",
            "Savaş öfkesi", "Battle fury", "Furia bellica", "Fureur guerrière", "Kampfwut", "Οργή μάχης", "Ярость боя", "战斗狂怒", "戰鬥狂怒", "Furia bélica", "Fúria de batalha", "戦闘の怒り", "전투의 분노");
        Reg(l, "SLOT_GoldRain",
            "Altın yağmuru", "Gold rain", "Pioggia d'oro", "Pluie d'or", "Goldregen", "Βροχή χρυσού", "Золотой дождь", "金币雨", "金幣雨", "Lluvia de oro", "Chuva de ouro", "黄金の雨", "황금비");
        Reg(l, "SLOT_Adrenaline",
            "Adrenalin", "Adrenaline", "Adrenalina", "Adrénaline", "Adrenalin", "Αδρεναλίνη", "Адреналин", "肾上腺素", "腎上腺素", "Adrenalina", "Adrenalina", "アドレナリン", "아드레날린");
        Reg(l, "SLOT_IronSkin",
            "Demir deri", "Iron skin", "Pelle di ferro", "Peau de fer", "Eisenhaut", "Σιδερένιο δέρμα", "Железная кожа", "铁肤", "鐵膚", "Piel de hierro", "Pele de ferro", "鉄の肌", "철의 피부");
        Reg(l, "SLOT_LifeForce",
            "Yaşam gücü", "Life force", "Forza vitale", "Force vitale", "Lebenskraft", "Ζωτική δύναμη", "Жизненная сила", "生命力", "生命力", "Fuerza vital", "Força vital", "生命力", "생명력");
        Reg(l, "SLOT_Precision",
            "Ölümcül isabet", "Deadly precision", "Mira letale", "Précision mortelle", "Tödliche Präzision", "Θανάσιμη ακρίβεια", "Меткость", "致命精准", "致命精準", "Precisión letal", "Precisão letal", "必殺の精度", "치명적 정밀도");
        Reg(l, "SLOT_Magnetic",
            "Manyetik alan", "Magnetic field", "Campo magnetico", "Champ magnétique", "Magnetfeld", "Μαγνητικό πεδίο", "Магнитное поле", "磁场", "磁場", "Campo magnético", "Campo magnético", "磁場", "자기장");
        Reg(l, "SLOT_Freeze",
            "Donma", "Freeze", "Gelo", "Gel", "Frost", "Πάγος", "Мороз", "冰冻", "冰凍", "Hielo", "Gelo", "凍結", "빙결");
        Reg(l, "SLOT_Frenzy",
            "Düşman öfkesi", "Enemy frenzy", "Furia nemica", "Rage ennemie", "Feindeswut", "Οργή εχθρών", "Ярость врагов", "敌人狂暴", "敵人狂暴", "Furia enemiga", "Fúria inimiga", "敵の狂乱", "적의 광란");
        Reg(l, "SLOT_Giant",
            "Dev laneti", "Giant curse", "Maledizione gigante", "Malédiction géante", "Riesenfluch", "Κατάρα γιγάντων", "Проклятие гиганта", "巨人诅咒", "巨人詛咒", "Maldición gigante", "Maldição gigante", "巨人の呪い", "거인의 저주");
        Reg(l, "SLOT_Weakness",
            "Zayıflık", "Weakness", "Debolezza", "Faiblesse", "Schwäche", "Αδυναμία", "Слабость", "虚弱", "虛弱", "Debilidad", "Fraqueza", "弱体化", "약화");
        Reg(l, "SLOT_Fragility",
            "Kırılganlık", "Fragility", "Fragilità", "Fragilité", "Gebrechlichkeit", "Ευθραυστότητα", "Хрупкость", "脆弱", "脆弱", "Fragilidad", "Fragilidade", "脆弱", "취약");
        Reg(l, "SLOT_HeavySteps",
            "Ağır adımlar", "Heavy steps", "Passi pesanti", "Pas lourds", "Schwere Schritte", "Βαριά βήματα", "Тяжёлые шаги", "沉重步伐", "沉重步伐", "Pasos pesados", "Passos pesados", "重い足取り", "무거운 발걸음");
        Reg(l, "SLOT_Poverty",
            "Yoksulluk", "Poverty", "Povertà", "Pauvreté", "Armut", "Φτώχεια", "Бедность", "贫困", "貧困", "Pobreza", "Pobreza", "貧困", "빈곤");
        Reg(l, "SLOT_Invasion",
            "Karanlık istila", "Dark invasion", "Invasione oscura", "Invasion sombre", "Dunkle Invasion", "Σκοτεινή εισβολή", "Вторжение тьмы", "黑暗入侵", "黑暗入侵", "Invasión oscura", "Invasão sombria", "闇の侵攻", "어둠의 침공");
        Reg(l, "SLOT_Drought",
            "Yaşam kuraklığı", "Life drought", "Siccità vitale", "Tarissement", "Lebensdürre", "Ξηρασία ζωής", "Иссушение", "生命枯竭", "生命枯竭", "Sequía vital", "Seca vital", "生命の渇き", "생명 고갈");
        Reg(l, "SLOT_Sluggish",
            "Yavaş silahlar", "Slow weapons", "Armi lente", "Armes lentes", "Träge Waffen", "Αργά όπλα", "Медленное оружие", "武器迟缓", "武器遲緩", "Armas lentas", "Armas lentas", "武器鈍化", "무기 둔화");
        Reg(l, "SLOT_Empowered",
            "Güçlü düşmanlar", "Empowered foes", "Nemici potenziati", "Ennemis renforcés", "Starke Feinde", "Ισχυροί εχθροί", "Сильные враги", "敌人强化", "敵人強化", "Enemigos fuertes", "Inimigos fortes", "敵強化", "적 강화");
        Reg(l, "SLOT_CURSE",
            "Lanet", "Curse", "Maledizione", "Malédiction", "Fluch", "Κατάρα", "Проклятие", "诅咒", "詛咒", "Maldición", "Maldição", "呪い", "저주");
        Reg(l, "SLOT_BOON",
            "Ödül", "Reward", "Premio", "Récompense", "Belohnung", "Αμοιβή", "Награда", "奖励", "獎勵", "Premio", "Prêmio", "報酬", "보상");
        Reg(l, "SLOT_SPIN",
            "SLOTLAR DÖNÜYOR…", "REELS SPINNING…", "RULLI IN MOVIMENTO…", "ROULEAUX EN ROTATION…", "WALZEN DREHEN…", "ΟΙ ΤΡΟΧΟΙ ΓΥΡΙΖΟΥΝ…", "БАРАБАНЫ ВРАЩАЮТСЯ…", "转轮旋转中…", "轉輪旋轉中…", "RODILLOS GIRANDO…", "ROLOS GIRANDO…", "リール回転中…", "릴 회전 중…");
        Reg(l, "SLOT_PULL",
            "KOLU ÇEK", "PULL LEVER", "TIRA LA LEVA", "TIREZ LE LEVIER", "HEBEL ZIEHEN", "ΤΡΑΒΗΞΤΕ ΤΟΝ ΜΟΧΛΟ", "ПОТЯНУТЬ РЫЧАГ", "拉动拉杆", "拉動拉桿", "TIRAR DE LA PALANCA", "PUXAR ALAVANCA", "レバーを引く", "레버 당기기");
        Reg(l, "SLOT_TEAM",
            "Takım", "Team", "Squadra", "Équipe", "Team", "Ομάδα", "Команда", "队伍", "隊伍", "Equipo", "Equipe", "チーム", "팀");
        Reg(l, "SLOT_SELF",
            "Kişisel", "Personal", "Personale", "Personnel", "Persönlich", "Προσωπικό", "Личное", "个人", "個人", "Personal", "Pessoal", "個人", "개인");
        Reg(l, "SLOT_COMMON",
            "Sıradan", "Common", "Comune", "Commun", "Gewöhnlich", "Κοινό", "Обычный", "普通", "普通", "Común", "Comum", "一般", "일반");
        Reg(l, "SLOT_RARE",
            "Ender", "Rare", "Raro", "Rare", "Selten", "Σπάνιο", "Редкий", "稀有", "稀有", "Raro", "Raro", "レア", "희귀");
        Reg(l, "SLOT_EPIC",
            "Nadir", "Epic", "Epico", "Épique", "Episch", "Επικό", "Эпический", "史诗", "史詩", "Épico", "Épico", "エピック", "영웅");
        Reg(l, "SLOT_LEGENDARY",
            "Efsanevi", "Legendary", "Leggendario", "Légendaire", "Legendär", "Θρυλικό", "Легендарный", "传说", "傳說", "Legendario", "Lendário", "伝説", "전설");
        Reg(l, "SLOT_LUCK",
            "Şans", "Luck", "Fortuna", "Chance", "Glück", "Τύχη", "Удача", "幸运", "幸運", "Suerte", "Sorte", "運", "행운");
        Reg(l, "SLOT_FUNDS",
            "Yetersiz altın", "Not enough gold", "Oro insufficiente", "Or insuffisant", "Zu wenig Gold", "Ανεπαρκής χρυσός", "Мало золота", "金币不足", "金幣不足", "Oro insuficiente", "Ouro insuficiente", "ゴールド不足", "골드 부족");
        Reg(l, "SLOT_GOLD",
            "Ortak Altın", "Shared Gold", "Oro condiviso", "Or partagé", "Gemeinsames Gold", "Κοινός χρυσός", "Общее золото", "共享金币", "共享金幣", "Oro compartido", "Ouro compartilhado", "共有ゴールド", "공유 골드");
        Reg(l, "TREASURE_GOBLIN",
            "Hazine goblini yakalandı", "Treasure goblin caught", "Goblin del tesoro catturato", "Gobelin au trésor capturé", "Schatzgoblin gefangen", "Το καλικάντζαρο πιάστηκε", "Гоблин с сокровищами пойман", "宝藏哥布林已捕获", "寶藏哥布林已捕獲", "Duende del tesoro capturado", "Goblin do tesouro capturado", "宝ゴブリン捕獲", "보물 고블린 포획");
        Reg(l, "SLOT_HEAL",
            "Tam şifa", "Full heal", "Cura completa", "Soin complet", "Volle Heilung", "Πλήρης θεραπεία", "Полное лечение", "完全治疗", "完全治療", "Curación total", "Cura total", "全回復", "완전 회복");
        Reg(l, "SLOT_KNOCK",
            "İtme", "Knockback", "Spinta", "Repoussement", "Rückstoß", "Απώθηση", "Отбрасывание", "击退", "擊退", "Empuje", "Repulsão", "ノックバック", "밀치기");
        Reg(l, "SLOT_CRIT",
            "Kritik hasar", "Crit damage", "Danno critico", "Dégâts critiques", "Krit. Schaden", "Κρίσιμη ζημιά", "Крит. урон", "暴击伤害", "暴擊傷害", "Daño crítico", "Dano crítico", "クリティカル威力", "치명타 피해");
        Reg(l, "SLOT_JUMP",
            "Hava zıplaması", "Air jump", "Salto aereo", "Saut aérien", "Luftsprung", "Άλμα στον αέρα", "Прыжок в воздухе", "空中跳跃", "空中跳躍", "Salto aéreo", "Salto aéreo", "空中ジャンプ", "공중 점프");
        Reg(l, "SLOT_SIZE",
            "Mermi boyutu", "Projectile size", "Dim. colpo", "Taille du projectile", "Projektilgröße", "Μέγεθος βλήματος", "Размер снаряда", "弹射物大小", "彈射物大小", "Tamaño del proyectil", "Tamanho do projétil", "弾サイズ", "발사체 크기");
        Reg(l, "SLOT_COOLDOWN",
            "Atış süresi", "Cooldown", "Ricarica", "Recharge", "Abklingzeit", "Χρόνος αναμονής", "Перезарядка", "冷却", "冷卻", "Recarga", "Recarga", "間隔", "발사 시간");
        Reg(l, "SLOT_GOLD_GAIN",
            "Altın kazancı", "Gold gain", "Guadagno oro", "Gain en or", "Goldbonus", "Κέρδος χρυσού", "Доход золота", "金币收益", "金幣收益", "Ganancia de oro", "Ganho de ouro", "ゴールド獲得", "골드 획득");
        Reg(l, "SLOT_WIPE",
            "Tüm düşmanları yok et", "Clear all enemies", "Elimina tutti i nemici", "Élimine tous les ennemis", "Alle Gegner besiegen", "Εξόντωση εχθρών", "Уничтожить всех врагов", "消灭所有敌人", "消滅所有敵人", "Elimina a todos los enemigos", "Elimina todos os inimigos", "敵全滅", "모든 적 처치");
        Reg(l, "SLOT_ELITE",
            "Elit hasarı", "Elite damage", "Danno élite", "Dégâts élite", "Elite-Schaden", "Ζημιά ελίτ", "Урон элите", "精英伤害", "精英傷害", "Daño a élites", "Dano a elites", "エリートダメージ", "정예 피해");
        Reg(l, "SLOT_REVIVE",
            "Diriliş", "Revive", "Rianimazione", "Réanimation", "Wiederbelebung", "Ανάσταση", "Воскрешение", "复活", "復活", "Revivir", "Reviver", "復活", "부활");
        Reg(l, "TREASURE_SHOWER",
            "Altın yağmuru", "Gold shower", "Pioggia di oro", "Pluie de or", "Goldregen", "Βροχή χρυσού", "Золотой дождь", "金币雨", "金幣雨", "Lluvia de oro", "Chuva de ouro", "ゴールドの雨", "골드 비");
        Reg(l, "UI_BOSS_HEADER",
            "BOSS — DALGA {0}", "BOSS — WAVE {0}", "BOSS — ONDATA {0}", "BOSS — VAGUE {0}", "BOSS — WELLE {0}", "BOSS — ΚΥΜΑ {0}",
            "БОСС — ВОЛНА {0}", "首领 — 第 {0} 波", "首領 — 第 {0} 波", "JEFE — OLEADA {0}", "CHEFE — ONDA {0}", "ボス — ウェーブ {0}", "보스 — 웨이브 {0}");

        Reg(l, "ITEM_ORBIT_SHIELD",
            "Yörünge Kalkanı", "Orbit Shield", "Scudo Orbitale", "Bouclier Orbital", "Orbitalschild", "Τροχιακή Ασπίδα",
            "Орбитальный щит", "轨道护盾", "軌道護盾", "Escudo Orbital", "Escudo Orbital", "オービットシールド", "궤도 방패");
        Reg(l, "STORE_ALREADY_OWNED",
            "[Zaten Sahipsin]\n<color=red>{0}</color>", "[Already Owned]\n<color=red>{0}</color>", "[Già Posseduto]\n<color=red>{0}</color>", "[Déjà Possédé]\n<color=red>{0}</color>", "[Bereits im Besitz]\n<color=red>{0}</color>", "[Το Έχετε Ήδη]\n<color=red>{0}</color>",
            "[Уже куплено]\n<color=red>{0}</color>", "[已拥有]\n<color=red>{0}</color>", "[已擁有]\n<color=red>{0}</color>", "[Ya Adquirido]\n<color=red>{0}</color>", "[Já Possui]\n<color=red>{0}</color>", "[所持済み]\n<color=red>{0}</color>", "[보유 중]\n<color=red>{0}</color>");
        Reg(l, "STORE_BUY_PROMPT",
            "[E] {0} Al\n<color=yellow>{1} Altın</color>", "[E] Buy {0}\n<color=yellow>{1} Gold</color>", "[E] Compra {0}\n<color=yellow>{1} Oro</color>", "[E] Acheter {0}\n<color=yellow>{1} Or</color>", "[E] {0} Kaufen\n<color=yellow>{1} Gold</color>", "[E] Αγορά {0}\n<color=yellow>{1} Χρυσός</color>",
            "[E] Купить {0}\n<color=yellow>{1} Золота</color>", "[E] 购买 {0}\n<color=yellow>{1} 金币</color>", "[E] 購買 {0}\n<color=yellow>{1} 金幣</color>", "[E] Comprar {0}\n<color=yellow>{1} Oro</color>", "[E] Comprar {0}\n<color=yellow>{1} Ouro</color>", "[E] {0} を購入\n<color=yellow>{1} ゴールド</color>", "[E] {0} 구매\n<color=yellow>{1} 골드</color>");
        Reg(l, "STORE_SOLD_OUT",
            "TÜKENDİ", "SOLD OUT", "ESAURITO", "ÉPUISÉ", "AUSVERKAUFT", "ΕΞΑΝΤΛΗΘΗΚΕ",
            "ПРОДАНО", "已售罄", "已售罄", "AGOTADO", "ESGOTADO", "売り切れ", "품절");
        Reg(l, "UI_SAFEZONE_TIMER",
            "GÜVENLİ MARKET SÜRESİ: {0}", "SAFE MARKET TIME: {0}", "TEMPO MERCATO SICURO: {0}", "TEMPS MARCHÉ SÛR : {0}", "SICHERE MARKTZEIT: {0}", "ΧΡΟΝΟΣ ΑΣΦΑΛΟΥΣ ΑΓΟΡΑΣ: {0}",
            "ВРЕМЯ В МАГАЗИНЕ: {0}", "安全商店时间: {0}", "安全商店時間: {0}", "TIEMPO EN TIENDA: {0}", "TEMPO NA LOJA: {0}", "安全ショップ時間: {0}", "안전 상점 시간: {0}");
        Reg(l, "UI_SAFEZONE_OVERTIME",
            "SÜRE DOLDU! ALANDAN ÇIK! (-{0} CAN/SN)", "TIME EXPIRED! LEAVE ZONE! (-{0} HP/S)", "TEMPO SCADUTO! ESCI DALLA ZONA! (-{0} PS/S)", "TEMPS ÉCOULÉ ! SORTEZ ! (-{0} PV/S)", "ZEIT ABGELAUFEN! ZONE VERLASSEN! (-{0} LP/S)", "ΤΕΛΟΣ ΧΡΟΝΟΥ! ΦΥΓΕΤΕ! (-{0} ΖΩΗ/Δ)",
            "ВРЕМЯ ВЫШЛО! ПОКИНЬТЕ ЗОНУ! (-{0} ОЗ/С)", "时间到！离开安全区！(-{0} 生命/秒)", "時間到！離開安全區！(-{0} 生命/秒)", "¡TIEMPO AGOTADO! ¡SAL DE LA ZONA! (-{0} PS/S)", "TEMPO ESGOTADO! SAIA DA ZONA! (-{0} PV/S)", "時間切れ！エリアから出ろ！(-{0} HP/秒)", "시간 초과! 구역을 벗어나세요! (-{0} HP/초)");

        Reg(l, "STORE_LEVEL_HEADER",
            "SEVİYE {0}", "LEVEL {0}", "LIVELLO {0}", "NIVEAU {0}", "STUFE {0}", "ΕΠΙΠΕΔΟ {0}",
            "УРОВЕНЬ {0}", "等级 {0}", "等級 {0}", "NIVEL {0}", "NÍVEL {0}", "レベル {0}", "레벨 {0}");
        Reg(l, "STORE_ACTION_BUY",
            "[E] Satın Al — {0} Altın", "[E] Buy — {0} Gold", "[E] Compra — {0} Oro", "[E] Acheter — {0} Or", "[E] Kaufen — {0} Gold", "[E] Αγορά — {0} Χρυσός",
            "[E] Купить — {0} Золота", "[E] 购买 — {0} 金币", "[E] 購買 — {0} 金幣", "[E] Comprar — {0} Oro", "[E] Comprar — {0} Ouro", "[E] 購入 — {0} ゴールド", "[E] 구매 — {0} 골드");
        Reg(l, "STORE_PRI_PROJ_COUNT",
            "+{0} Mermi Sayısı", "+{0} Projectile Count", "+{0} Proiettili", "+{0} Projectiles", "+{0} Projektile", "+{0} Βλήματα",
            "+{0} Снарядов", "+{0} 弹射物数量", "+{0} 彈射物數量", "+{0} Proyectiles", "+{0} Projéteis", "+{0} 発射数", "+{0} 발사체 수");
        Reg(l, "STORE_SEC_PROJ_COUNT",
            "+{0} Eksik Can Yenileme", "+{0} Missing HP Heal", "+{0} Cura PS Mancanti", "+{0} Soin PV Manquants", "+{0} Fehlende LP Heilen", "+{0} Θεραπεία Ζωής",
            "+{0} Лечение недостающего ОЗ", "+{0} 已损生命恢复", "+{0} 已損生命恢復", "+{0} Curación de PS", "+{0} Cura de PV", "+{0} 減少HP回復", "+{0} 잃은 체력 회복");
        Reg(l, "STORE_PRI_PROJ_SIZE",
            "+%{0} Mermi Boyutu", "+{0}% Projectile Size", "+{0}% Dimensione Colpo", "+{0}% Taille Projectile", "+{0}% Projektilgröße", "+{0}% Μέγεθος Βλήματος",
            "+{0}% Размер снаряда", "+{0}% 弹射物大小", "+{0}% 彈射物大小", "+{0}% Tamaño Proyectil", "+{0}% Tamanho Projétil", "+{0}% 弾サイズ", "+{0}% 발사체 크기");
        Reg(l, "STORE_SEC_PROJ_SIZE",
            "-{0}sn Atış Süresi & +%{1} Hız", "-{0}s Fire Cooldown & +{1}% Speed", "-{0}s Ricarica & +{1}% Velocità", "-{0}s Temps de Tir & +{1}% Vitesse", "-{0}s Schusszeit & +{1}% Tempo", "-{0}δ Χρόνος Βολής & +{1}% Ταχ.",
            "-{0}с Перезарядка и +{1}% Скор.", "-{0}秒 射击冷却 & +{1}% 弹速", "-{0}秒 射擊冷卻 & +{1}% 彈速", "-{0}s Enfriamiento y +{1}% Vel.", "-{0}s Recarga e +{1}% Vel.", "-{0}秒 発射間隔 & +{1}% 弾速", "-{0}초 발사 쿨타임 & +{1}% 탄속");
        Reg(l, "STORE_PRI_LUCK",
            "+{0} Şans (Jackpot)", "+{0} Luck (Jackpot)", "+{0} Fortuna (Jackpot)", "+{0} Chance (Jackpot)", "+{0} Glück (Jackpot)", "+{0} Τύχη (Jackpot)",
            "+{0} Удача (Джекпот)", "+{0} 幸运 (大奖)", "+{0} 幸運 (大獎)", "+{0} Suerte (Jackpot)", "+{0} Sorte (Jackpot)", "+{0} 運 (ジャックポット)", "+{0} 행운 (잭팟)");
        Reg(l, "STORE_SEC_LUCK",
            "+{0} Havada Zıplama", "+{0} Air Jump", "+{0} Salto in Aria", "+{0} Saut Aérien", "+{0} Luftsprung", "+{0} Άλμα στον Αέρα",
            "+{0} Прыжок в воздухе", "+{0} 空中跳跃", "+{0} 空中跳躍", "+{0} Salto en el Aire", "+{0} Salto no Ar", "+{0} 空中ジャンプ", "+{0} 공중 점프");
        Reg(l, "STORE_PRI_JUMP",
            "+{0} Zıplama Gücü", "+{0} Jump Force", "+{0} Forza di Salto", "+{0} Force de Saut", "+{0} Sprungkraft", "+{0} Δύναμη Άλματος",
            "+{0} Сила прыжка", "+{0} 跳跃力", "+{0} 跳躍力", "+{0} Fuerza de Salto", "+{0} Força de Salto", "+{0} ジャンプ力", "+{0} 점프력");
        Reg(l, "STORE_SEC_JUMP",
            "+{0} Düşmana Mermi Sekmesi", "+{0} Enemy Ricochet Bounces", "+{0} Rimbalzi Proiettile", "+{0} Ricochets", "+{0} Abpraller", "+{0} Αναπηδήσεις",
            "+{0} Рикошет по врагам", "+{0} 弹射次数", "+{0} 彈射次數", "+{0} Rebotes", "+{0} Ricochetes", "+{0} 跳弾回数", "+{0} 탄환 도탄 수");
        Reg(l, "STORE_PRI_ARMOR",
            "+{0} Zırh", "+{0} Armor", "+{0} Armatura", "+{0} Armure", "+{0} Rüstung", "+{0} Πανοπλία",
            "+{0} Броня", "+{0} 护甲", "+{0} 護甲", "+{0} Armadura", "+{0} Armadura", "+{0} アーマー", "+{0} 방어력");
        Reg(l, "STORE_SEC_ARMOR",
            "+%{0} Elit Hasarı", "+{0}% Elite Damage", "+{0}% Danno Elite", "+{0}% Dégâts Élite", "+{0}% Elite-Schaden", "+{0}% Ζημιά σε Ελίτ",
            "+{0}% Урон по элите", "+{0}% 精英伤害", "+{0}% 精英傷害", "+{0}% Daño a Élite", "+{0}% Dano a Elite", "+{0}% エリートダメージ", "+{0}% 엘리트 피해");
        Reg(l, "STORE_PRI_LIFESTEAL",
            "+%{0} Can Çalma", "+{0}% Life Steal", "+{0}% Rubavita", "+{0}% Vol de Vie", "+{0}% Lebensraub", "+{0}% Αρπαγή Ζωής",
            "+{0}% Вампиризм", "+{0}% 生命偷取", "+{0}% 生命偷取", "+{0}% Robo de Vida", "+{0}% Roubo de Vida", "+{0}% ライフスティール", "+{0}% 생명력 흡수");
        Reg(l, "STORE_SEC_LIFESTEAL",
            "+%{0} Elit Çıkma Şansı", "+{0}% Elite Spawn Chance", "+{0}% Probabilità Elite", "+{0}% Apparition Élite", "+{0}% Elite-Chance", "+{0}% Πιθανότητα Ελίτ",
            "+{0}% Шанс появления элиты", "+{0}% 精英刷新率", "+{0}% 精英刷新率", "+{0}% Aparición de Élite", "+{0}% Chance de Elite", "+{0}% エリート出現率", "+{0}% 엘리트 출현 확률");
        Reg(l, "STORE_PRI_DAMAGE",
            "+%{0} Hasar", "+{0}% Damage", "+{0}% Danno", "+{0}% Dégâts", "+{0}% Schaden", "+{0}% Ζημιά",
            "+{0}% Урон", "+{0}% 伤害", "+{0}% 傷害", "+{0}% Daño", "+{0}% Dano", "+{0}% ダメージ", "+{0}% 피해량");
        Reg(l, "STORE_SEC_DAMAGE",
            "+%{0} Altın Kazancı", "+{0}% Gold Gain", "+{0}% Guadagno Oro", "+{0}% Gain d'Or", "+{0}% Goldbonus", "+{0}% Κέρδος Χρυσού",
            "+{0}% Добыча золота", "+{0}% 金币获取", "+{0}% 金幣獲取", "+{0}% Ganancia de Oro", "+{0}% Ganho de Ouro", "+{0}% ゴールド獲得量", "+{0}% 골드 획득량");
        Reg(l, "STORE_PRI_ATKSPEED",
            "+%{0} Atak Hızı", "+{0}% Attack Speed", "+{0}% Velocità d'Attacco", "+{0}% Vitesse d'Attaque", "+{0}% Angriffstempo", "+{0}% Ταχύτητα Επίθεσης",
            "+{0}% Скорость атаки", "+{0}% 攻击速度", "+{0}% 攻擊速度", "+{0}% Vel. de Ataque", "+{0}% Vel. de Ataque", "+{0}% 攻撃速度", "+{0}% 공격 속도");
        Reg(l, "STORE_SEC_ATKSPEED",
            "+%{0} Düşman Hızı", "+{0}% Enemy Speed", "+{0}% Velocità Nemici", "+{0}% Vitesse Ennemis", "+{0}% Gegnertempo", "+{0}% Ταχύτητα Εχθρών",
            "+{0}% Скорость врагов", "+{0}% 敌人速度", "+{0}% 敵人速度", "+{0}% Vel. de Enemigos", "+{0}% Vel. dos Inimigos", "+{0}% 敵の移動速度", "+{0}% 적 이동 속도");
        Reg(l, "STORE_PRI_MOVESPEED",
            "+{0} Karakter Hızı", "+{0} Move Speed", "+{0} Velocità Movimento", "+{0} Vitesse Déplacement", "+{0} Lauftempo", "+{0} Ταχύτητα Κίνησης",
            "+{0} Скорость движения", "+{0} 移动速度", "+{0} 移動速度", "+{0} Vel. de Movimiento", "+{0} Vel. de Movimento", "+{0} 移動速度", "+{0} 이동 속도");
        Reg(l, "STORE_SEC_MOVESPEED",
            "+%{0} Düşman Hasarı", "+{0}% Enemy Damage", "+{0}% Danno Nemici", "+{0}% Dégâts Ennemis", "+{0}% Gegnerschaden", "+{0}% Ζημιά Εχθρών",
            "+{0}% Урон врагов", "+{0}% 敌人伤害", "+{0}% 敵人傷害", "+{0}% Daño de Enemigos", "+{0}% Dano dos Inimigos", "+{0}% 敵のダメージ", "+{0}% 적 공격력");
        Reg(l, "STORE_PRI_MAXHP",
            "+{0} Maksimum Can", "+{0} Max Health", "+{0} Salute Massima", "+{0} PV Maximum", "+{0} Maximale LP", "+{0} Μέγιστη Ζωή",
            "+{0} Макс. здоровье", "+{0} 最大生命值", "+{0} 最大生命值", "+{0} Salud Máxima", "+{0} Vida Máxima", "+{0} 最大HP", "+{0} 최대 체력");
        Reg(l, "STORE_SEC_MAXHP",
            "-{0} Zırh Düşüşü", "-{0} Armor Penalty", "-{0} Penalità Armatura", "-{0} Malus d'Armure", "-{0} Rüstungsabzug", "-{0} Μείωση Πανοπλίας",
            "-{0} Штраф к броне", "-{0} 护甲降低", "-{0} 護甲降低", "-{0} Penalización Armadura", "-{0} Penalidade Armadura", "-{0} アーマー減少", "-{0} 방어력 감소");
        Reg(l, "STORE_PRI_MAGNET",
            "+{0}m Altın Çekim Gücü", "+{0}m Gold Magnet Range", "+{0}m Magnete Oro", "+{0}m Aimant à Or", "+{0}m Goldmagnet", "+{0}m Μαγνήτης Χρυσού",
            "+{0}м Магнит золота", "+{0}米 金币磁铁范围", "+{0}米 金幣磁鐵範圍", "+{0}m Imán de Oro", "+{0}m Ímã de Ouro", "+{0}m ゴールド磁力範囲", "+{0}m 골드 자석 범위");
        Reg(l, "STORE_SEC_MAGNET_CRIT",
            "+%{0} Kritik Vurma Şansı", "+{0}% Critical Hit Chance", "+{0}% Probabilità Critico", "+{0}% Chance Critique", "+{0}% Kritische Trefferchance", "+{0}% Πιθανότητα Κρίσιμου",
            "+{0}% Шанс крит. удара", "+{0}% 暴击率", "+{0}% 暴擊率", "+{0}% Prob. de Crítico", "+{0}% Chance de Crítico", "+{0}% クリティカル率", "+{0}% 치명타 확률");
        Reg(l, "STORE_PRI_CRITDMG",
            "+%{0} Kritik Hasar", "+{0}% Critical Damage", "+{0}% Danno Critico", "+{0}% Dégâts Critiques", "+{0}% Kritischer Schaden", "+{0}% Κρίσιμη Ζημιά",
            "+{0}% Крит. урон", "+{0}% 暴击伤害", "+{0}% 暴擊傷害", "+{0}% Daño Crítico", "+{0}% Dano Crítico", "+{0}% クリティカルダメージ", "+{0}% 치명타 피해");
        Reg(l, "STORE_SEC_CRITDMG_PENALTY",
            "+{0}sn Atış Süresi", "+{0}s Fire Cooldown", "+{0}s Tempo di Tiro", "+{0}s Temps de Tir", "+{0}s Schusszeit", "+{0}δ Χρόνος Βολής",
            "+{0}с Перезарядка", "+{0}秒 射击冷却", "+{0}秒 射擊冷卻", "+{0}s Tiempo de Disparo", "+{0}s Tempo de Disparo", "+{0}秒 発射間隔", "+{0}초 발사 시간");
        Reg(l, "STORE_SEC_CRITDMG_BONUS",
            "-{0}sn Atış Süresi", "-{0}s Fire Cooldown", "-{0}s Tempo di Tiro", "-{0}s Temps de Tir", "-{0}s Schusszeit", "-{0}δ Χρόνος Βολής",
            "-{0}с Перезарядка", "-{0}秒 射击冷却", "-{0}秒 射擊冷卻", "-{0}s Tiempo de Disparo", "-{0}s Tempo de Disparo", "-{0}秒 発射間隔", "-{0}초 발사 시간");

        Reg(l, "TAB_STATS_TITLE",
            "İSTATİSTİKLER", "STATISTICS", "STATISTICHE", "STATISTIQUES", "STATISTIKEN", "ΣΤΑΤΙΣΤΙΚΑ",
            "СТАТИСТИКА", "属性统计", "屬性統計", "ESTADÍSTICAS", "ESTATÍSTICAS", "ステータス", "능력치 통계");
        Reg(l, "TAB_YOU_BADGE",
            "(SEN)", "(YOU)", "(TU)", "(VOUS)", "(DU)", "(ΕΣΥ)",
            "(ВЫ)", "(你)", "(你)", "(TÚ)", "(VOCÊ)", "(あなた)", "(나)");
        Reg(l, "TAB_DEAD_BADGE",
            "[ÖLDÜ]", "[DEAD]", "[MORTO]", "[MORT]", "[TOT]", "[ΝΕΚΡΟΣ]",
            "[МЕРТВ]", "[阵亡]", "[陣亡]", "[MUERTO]", "[MORTO]", "[死亡]", "[사망]");
        Reg(l, "TAB_KILLS_LABEL",
            "Öldürülen Düşman: <b><color=#FFE047>{0}</color></b>", "Enemies Killed: <b><color=#FFE047>{0}</color></b>", "Nemici Uccisi: <b><color=#FFE047>{0}</color></b>", "Ennemis Tués : <b><color=#FFE047>{0}</color></b>", "Getötete Feinde: <b><color=#FFE047>{0}</color></b>", "Εχθροί: <b><color=#FFE047>{0}</color></b>",
            "Убито врагов: <b><color=#FFE047>{0}</color></b>", "击杀敌人: <b><color=#FFE047>{0}</color></b>", "擊殺敵人: <b><color=#FFE047>{0}</color></b>", "Enemigos Abatidos: <b><color=#FFE047>{0}</color></b>", "Inimigos Mortos: <b><color=#FFE047>{0}</color></b>", "撃破数: <b><color=#FFE047>{0}</color></b>", "처치한 적: <b><color=#FFE047>{0}</color></b>");
        Reg(l, "TAB_STAT_MAXHP",
            "Maksimum Can", "Max Health", "Salute Massima", "PV Maximum", "Maximale LP", "Μέγιστη Ζωή",
            "Макс. здоровье", "最大生命值", "最大生命值", "Salud Máxima", "Vida Máxima", "最大HP", "최대 체력");
        Reg(l, "TAB_STAT_HEAL_ON_BUY",
            "Can Yenilenmesi (Alım Başı)", "Heal on Purchase", "Cura per Acquisto", "Soin par Achat", "Heilung pro Kauf", "Θεραπεία ανά Αγορά",
            "Лечение при покупке", "购买恢复生命", "購買恢復生命", "Curación por Compra", "Cura por Compra", "購入時HP回復", "구매 시 회복");
        Reg(l, "TAB_STAT_LIFESTEAL",
            "Can Çalma", "Life Steal", "Rubavita", "Vol de Vie", "Lebensraub", "Αρπαγή Ζωής",
            "Вампиризм", "生命偷取", "生命偷取", "Robo de Vida", "Roubo de Vida", "ライフスティール", "생명력 흡수");
        Reg(l, "TAB_STAT_ARMOR",
            "Zırh (Hasar Azaltma)", "Armor (Mitigation)", "Armatura (Riduzione)", "Armure (Réduction)", "Rüstung (Reduktion)", "Πανοπλία (Μείωση)",
            "Броня (Защита)", "护甲 (减伤)", "護甲 (減傷)", "Armadura (Reducción)", "Armadura (Redução)", "アーマー (軽減)", "방어력 (피해 감소)");
        Reg(l, "TAB_STAT_ARMOR_UNIT",
            "Zırh", "Armor", "Armatura", "Armure", "Rüstung", "Πανοπλία",
            "Броня", "护甲", "護甲", "Armadura", "Armadura", "アーマー", "방어력");
        Reg(l, "TAB_STAT_DMG_MULT",
            "Hasar Çarpanı", "Damage Multiplier", "Moltiplicatore Danno", "Multiplicateur Dégâts", "Schadensfaktor", "Πολλαπλασιαστής Ζημιάς",
            "Множитель урона", "伤害倍率", "傷害倍率", "Multiplicador de Daño", "Multiplicador de Dano", "ダメージ倍率", "피해 배율");
        Reg(l, "TAB_STAT_CRIT_CHANCE",
            "Kritik Vurma Şansı", "Crit Chance", "Probabilità Critico", "Chance Critique", "Krit. Trefferchance", "Πιθανότητα Κρίσιμου",
            "Шанс крит. удара", "暴击率", "暴擊率", "Prob. de Crítico", "Chance de Crítico", "クリティカル率", "치명타 확률");
        Reg(l, "TAB_STAT_CRIT_DMG",
            "Kritik Hasar & Atış Süresi", "Crit Damage & Cooldown", "Danno Critico & Ricarica", "Dégâts Crit. & Cadence", "Krit. Schaden & Schusszeit", "Κρίσιμη Ζημιά & Χρόνος",
            "Крит. урон и перезарядка", "暴击伤害 & 冷却", "暴擊傷害 & 冷卻", "Daño Crítico y Cadencia", "Dano Crítico e Recarga", "クリティカル威力 & 間隔", "치명타 피해 & 발사 시간");
        Reg(l, "TAB_STAT_ATK_SPEED",
            "Atak Hızı", "Attack Speed", "Velocità d'Attacco", "Vitesse d'Attaque", "Angriffstempo", "Ταχύτητα Επίθεσης",
            "Скорость атаки", "攻击速度", "攻擊速度", "Velocidad de Ataque", "Velocidade de Ataque", "攻撃速度", "공격 속도");
        Reg(l, "TAB_STAT_PROJ_COUNT",
            "Mermi Sayısı", "Projectile Count", "Numero Proiettili", "Projectiles", "Projektile", "Βλήματα",
            "Количество снарядов", "弹射物数量", "彈射物數量", "Proyectiles", "Projéteis", "発射数", "발사체 수");
        Reg(l, "TAB_STAT_MOVE_SPEED",
            "Karakter Hızı", "Move Speed", "Velocità Movimento", "Vitesse Déplacement", "Lauftempo", "Ταχύτητα Κίνησης",
            "Скорость движения", "移动速度", "移動速度", "Velocidad de Movimiento", "Velocidad de Movimento", "移動速度", "이동 속도");
        Reg(l, "TAB_STAT_PROJ_SIZE_SPD",
            "Mermi Boyutu & Hızı", "Projectile Size & Speed", "Dimensione e Vel. Colpo", "Taille & Vit. Projectile", "Projektilgröße & -tempo", "Μέγεθος & Ταχ. Βλήματος",
            "Размер и скор. снаряда", "弹射物大小 & 弹速", "彈射物大小 & 彈速", "Tamaño y Vel. Proyectil", "Tamanho e Vel. Projétil", "弾サイズ & 弾速", "발사체 크기 & 탄속");
        Reg(l, "TAB_STAT_JUMP_RICOCHET",
            "Zıplama & Mermi Sekmesi", "Jump & Ricochet", "Salto e Rimbalzo", "Saut & Ricochet", "Sprung & Abpraller", "Άλμα & Αναπήδηση",
            "Прыжок и рикошет", "跳跃 & 弹射", "跳躍 & 彈射", "Salto y Rebote", "Salto e Ricochete", "ジャンプ & 跳弾", "점프 & 도탄");
        Reg(l, "TAB_STAT_BOUNCE_UNIT",
            "Sekme", "Bounces", "Rimbalzi", "Rebonds", "Abpraller", "Αναπηδήσεις",
            "Рикошет", "次弹射", "次彈射", "Rebotes", "Ricochetes", "跳弾", "도탄");
        Reg(l, "TAB_STAT_LUCK_AIRJUMP",
            "Şans (Jackpot) & Hava Zıplaması", "Luck (Jackpot) & Air Jumps", "Fortuna e Salti in Aria", "Chance & Sauts Aériens", "Glück & Luftsprünge", "Τύχη & Άλματα Αέρα",
            "Удача и прыжки в воздухе", "幸运 & 空中跳跃", "幸運 & 空中跳躍", "Suerte y Saltos Aéreos", "Sorte e Saltos no Ar", "運 & 空中ジャンプ", "행운 & 공중 점프");
        Reg(l, "TAB_STAT_MAGNET",
            "Altın Çekme Mesafesi", "Gold Magnet Range", "Raggio Magnete Oro", "Portée Aimant à Or", "Goldmagnet-Radius", "Εμβέλεια Μαγνήτη",
            "Радиус магнита золота", "金币磁铁范围", "金幣磁鐵範圍", "Rango Imán de Oro", "Alcance Ímã de Ouro", "ゴールド磁力範囲", "골드 자석 범위");
        Reg(l, "TAB_STAT_GOLD_ELITE",
            "Altın Kazancı & Elit Hasarı", "Gold Gain & Elite Damage", "Guadagno Oro e Danno Elite", "Gain d'Or & Dégâts Élite", "Goldbonus & Elite-Schaden", "Κέρδος Χρυσού & Ελίτ",
            "Золото и урон по элите", "金币获取 & 精英伤害", "金幣獲取 & 精英傷害", "Ganancia Oro y Daño Élite", "Ganho Ouro e Dano Elite", "ゴールド獲得 & エリート威力", "골드 획득 & 엘리트 피해");

        Reg(l, "UI_REVIVE_HOLD",
            "R basılı tut", "Hold R", "Tieni premuto R", "Maintenez R", "R gedrückt halten", "Κρατήστε πατημένο το R", "Удерживайте R", "按住 R", "按住 R", "Mantén R", "Segure R", "R 長押し", "R 길게 누르기");
        Reg(l, "UI_REVIVE_ACTION",
            "Canlandır", "Revive", "Rianima", "Réanimer", "Wiederbeleben", "Αναζωογόνηση",
            "Оживить", "救援", "救援", "Revivir", "Reviver", "蘇生", "부활시키기");
        Reg(l, "UI_KNOCKED_WAITING",
            "Yerde Düştün! Yardım Bekleniyor...", "Knocked Down! Waiting for Revive...", "A Terra! In attesa di soccorso...", "À Terre ! En attente de secours...", "Am Boden! Warte auf Hilfe...", "Στο Έδαφος! Αναμονή για βοήθεια...",
            "Вы ранены! Ожидание помощи...", "倒地不起！等待队友救援...", "倒地不起！等待隊友救援...", "¡Derribado! Esperando ayuda...", "Derrubado! Aguardando socorro...", "ダウン中！救助を待っています...", "기절 상태! 구조를 기다리는 중...");
        Reg(l, "UI_BEING_REVIVED",
            "Takım Arkadaşın Seni Kaldırıyor...", "Teammate is Reviving You...", "Un compagno ti sta rianimando...", "Un allié vous réanime...", "Teamkollege belebt dich wieder...", "Ο συμπαίκτης σε επαναφέρει...",
            "Союзник поднимает вас...", "队友正在救援你...", "隊友正在救援你...", "Un compañero te está reviviendo...", "Um aliado está revivendo você...", "味方が蘇生しています...", "아군이 당신을 부활시키는 중...");
        Reg(l, "UI_SPECTATING_PROMPT",
            "İzleniyor: {0}  [Sol Tık: Oyuncu Değiştir]", "Spectating: {0}  [Left Click: Switch Player]", "Osservando: {0}  [Clic SX: Cambia Giocatore]", "Spectateur : {0}  [Clic Gauche : Changer]", "Zuschauen: {0}  [Linksklick: Spieler wechseln]", "Παρακολούθηση: {0}  [Αριστερό Κλικ: Αλλαγή]",
            "Наблюдение: {0}  [ЛКМ: Сменить игрока]", "正在观战: {0}  [左键: 切换玩家]", "正在觀戰: {0}  [左鍵: 切換玩家]", "Espectando: {0}  [Clic Izq: Cambiar]", "Assistindo: {0}  [Clique Esq: Trocar]", "観戦中: {0}  [左クリック: 切替]", "관전 중: {0}  [좌클릭: 플레이어 전환]");
        Reg(l, "UI_GAMEOVER_TITLE",
            "OYUN BİTTİ", "GAME OVER", "PARTITA FINITA", "FIN DE PARTIE", "SPIEL VORBEI", "ΤΕΛΟΣ ΠΑΙΧΝΙΔΙΟΥ",
            "ИГРА ОКОНЧЕНА", "游戏结束", "遊戲結束", "FIN DEL JUEGO", "FIM DE JOGO", "ゲームオーバー", "게임 오버");
        Reg(l, "UI_SURVIVAL_TIME",
            "Hayatta Kalınan Süre", "Survival Time", "Tempo di Sopravvivenza", "Temps de Survie", "Überlebenszeit", "Χρόνος Επιβίωσης",
            "Время выживания", "生存时间", "生存時間", "Tiempo Sobrevivido", "Tempo de Sobrevivência", "生存時間", "생존 시간");
        Reg(l, "BTN_PLAY_AGAIN",
            "TEKRAR OYNA", "PLAY AGAIN", "GIOCA ANCORA", "REJOUER", "NOCHMAL SPIELEN", "ΠΑΙΞΤΕ ΞΑΝΑ",
            "ИГРАТЬ СНОВА", "再玩一次", "再玩一次", "JUGAR DE NUEVO", "JOGAR NOVAMENTE", "もう一度プレイ", "다시 플레이");
        Reg(l, "BTN_RETURN_LOBBY",
            "LOBİYE DÖN", "RETURN TO LOBBY", "TORNA ALLA LOBBY", "RETOUR AU SALON", "ZURÜCK ZUR LOBBY", "ΕΠΙΣΤΡΟΦΗ ΣΤΟ ΛΟΜΠΙ",
            "В ЛОББИ", "返回大厅", "返回大廳", "VOLVER AL SALÓN", "VOLTAR AO LOBBY", "ロビーへ戻る", "로비로 돌아가기");

        Reg(l, "PAUSE_TITLE",
            "OYUN DURAKLATILDI", "GAME PAUSED", "GIOCO IN PAUSA", "JEU EN PAUSE", "SPIEL PAUSIERT", "ΠΑΥΣΗ ΠΑΙΧΝΙΔΙΟΥ",
            "ПАУЗА", "游戏暂停", "遊戲暫停", "JUEGO EN PAUSA", "JOGO PAUSADO", "ポーズ", "일시정지");
        Reg(l, "BTN_RESUME",
            "DEVAM ET", "RESUME", "RIPRENDI", "REPRENDRE", "WEITER", "ΣΥΝΕΧΕΙΑ",
            "ПРОДОЛЖИТЬ", "继续游戏", "繼續遊戲", "CONTINUAR", "CONTINUAR", "再開する", "계속하기");
        Reg(l, "BTN_MAIN_MENU",
            "ANA MENÜYE DÖN", "MAIN MENU", "MENU PRINCIPALE", "MENU PRINCIPAL", "HAUPTMENÜ", "ΚΥΡΙΩΣ ΜΕΝΟΥ",
            "ГЛАВНОЕ МЕНЮ", "返回主菜单", "返回主選單", "MENÚ PRINCIPAL", "MENU PRINCIPAL", "メインメニュー", "메인 메뉴");
        Reg(l, "CONFIRM_LEAVE_TITLE",
            "ANA MENÜYE DÖNÜLSÜN MÜ?", "RETURN TO MAIN MENU?", "TORNARE AL MENU?", "QUITTER LA PARTIE ?", "ZUM HAUPTMENÜ?", "ΕΠΙΣΤΡΟΦΗ ΣΤΟ ΜΕΝΟΥ;",
            "ВЫЙТИ В ГЛАВНОЕ МЕНЮ?", "确定返回主菜单吗？", "確定返回主選單嗎？", "¿VOLVER AL MENÚ?", "VOLTAR AO MENU?", "メインメニューに戻りますか？", "메인 메뉴로 돌아가시겠습니까?");
        Reg(l, "CONFIRM_LEAVE_DESC",
            "Mevcut oyun ilerlemeniz sona erecek. Emin misiniz?", "Your current match progress will end. Are you sure?", "I progressi attuali andranno persi. Sei sicuro?", "Votre progression actuelle sera perdue. Êtes-vous sûr ?", "Dein aktueller Fortschritt geht verloren. Bist du sicher?", "Η πρόοδός σας θα χαθεί. Είστε σίγουροι;",
            "Текущий прогресс боя будет потерян. Вы уверены?", "当前对局进度将会结束，确定要退出吗？", "當前對局進度將會結束，確定要退出嗎？", "Tu progreso actual terminará. ¿Estás seguro?", "Seu progresso atual será perdido. Tem certeza?", "現在の進行状況は失われます。よろしいですか？", "현재 게임 진행 상황이 종료됩니다. 확실합니까?");
        Reg(l, "BTN_YES",
            "EVET", "YES", "SÌ", "OUI", "JA", "ΝΑΙ",
            "ДА", "是", "是", "SÍ", "SIM", "はい", "예");
        Reg(l, "BTN_NO",
            "HAYIR", "NO", "NO", "NON", "NEIN", "ΟΧΙ",
            "НЕТ", "否", "否", "NO", "NÃO", "いいえ", "아니요");

        Reg(l, "SET_RESOLUTION",
            "Ekran Çözünürlüğü", "Resolution", "Risoluzione", "Résolution", "Auflösung", "Ανάλυση",
            "Разрешение", "屏幕分辨率", "螢幕解析度", "Resolución", "Resolução", "解像度", "해상도");
        Reg(l, "SET_HERTZ",
            "Yenileme Hızı (Hz)", "Refresh Rate (Hz)", "Frequenza (Hz)", "Fréquence (Hz)", "Bildwiederholrate (Hz)", "Ρυθμός Ανανέωσης (Hz)",
            "Частота (Гц)", "刷新率 (Hz)", "刷新率 (Hz)", "Tasa de Refresco (Hz)", "Taxa de Atualização (Hz)", "リフレッシュレート", "주사율 (Hz)");
        Reg(l, "SET_MONITOR",
            "Monitör Seçimi", "Target Monitor", "Monitor", "Écran / Moniteur", "Monitor", "Οθόνη",
            "Монитор", "显示器选择", "顯示器選擇", "Monitor", "Monitor", "モニター選択", "모니터 선택");
        Reg(l, "SET_FULLSCREEN",
            "Ekran Modu", "Display Mode", "Modalità Schermo", "Mode d'Affichage", "Anzeigemodus", "Λειτουργία Οθόνης",
            "Режим экрана", "显示模式", "顯示模式", "Modo de Pantalla", "Modo de Tela", "画面モード", "화면 모드");
        Reg(l, "MODE_FULLSCREEN",
            "Tam Ekran", "Fullscreen", "Schermo Intero", "Plein Écran", "Vollbild", "Πλήρης Οθόνη",
            "Полный экран", "全屏", "全螢幕", "Pantalla Completa", "Tela Cheia", "フルスクリーン", "전체 화면");
        Reg(l, "MODE_WINDOWED",
            "Pencere Modu", "Windowed", "Finestra", "Fenêtré", "Fenstermodus", "Παράθυρο",
            "В окне", "窗口模式", "視窗模式", "Modo Ventana", "Modo Janela", "ウィンドウ", "창 모드");
        Reg(l, "SET_MASTER_VOL",
            "Genel Ses", "Master Volume", "Volume Generale", "Volume Principal", "Gesamtlautstärke", "Γενική Ένταση",
            "Общая громкость", "主音量", "主音量", "Volumen General", "Volume Geral", "マスター音量", "전체 음량");
        Reg(l, "SET_MUSIC_VOL",
            "Müzik Sesi", "Music Volume", "Volume Musica", "Volume Musique", "Musiklautstärke", "Ένταση Μουσικής",
            "Громкость музыки", "音乐音量", "音樂音量", "Volumen de Música", "Volume da Música", "BGM音量", "배경음 음량");
        Reg(l, "SET_SFX_VOL",
            "Efekt Sesi", "SFX Volume", "Volume Effetti", "Volume Effets", "Effektlautstärke", "Ένταση Εφέ",
            "Громкость эффектов", "音效音量", "音效音量", "Volumen de Efectos", "Volume de Efeitos", "効果音", "효과음 음량");
        Reg(l, "SET_AIM_MODE",
            "Nişan Modu", "Aim Mode", "Modalità Mira", "Mode de Visée", "Zielmodus", "Λειτουργία Σκόπευσης",
            "Режим прицеливания", "瞄准模式", "瞄準模式", "Modo de Apuntado", "Modo de Mira", "エイムモード", "조준 모드");
        Reg(l, "AIM_AUTO",
            "OTOMATİK NİŞAN", "AUTO AIM", "MIRA AUTOMATICA", "VISÉE AUTO", "AUTO-ZIELEN", "ΑΥΤΟΜΑΤΗ ΣΚΟΠΕΥΣΗ",
            "АВТОПРИЦЕЛ", "自动瞄准", "自動瞄準", "APUNTADO AUTO", "MIRA AUTOMÁTICA", "オートエイム", "자동 조준");
        Reg(l, "AIM_MANUAL",
            "MANUEL NİŞAN (CROSSHAIR)", "MANUAL AIM (CROSSHAIR)", "MIRA MANUALE", "VISÉE MANUELLE", "MANUELLES ZIELEN", "ΧΕΙΡΟΚΙΝΗΤΗ ΣΚΟΠΕΥΣΗ",
            "РУЧНОЙ ПРИЦЕЛ", "手动瞄准 (准星)", "手動瞄準 (準星)", "APUNTADO MANUAL", "MIRA MANUAL", "マニュアル (照準)", "수동 조준 (조준점)");
        Reg(l, "SET_CAM_SENS",
            "Kamera Hassasiyeti", "Camera Sensitivity", "Sensibilità Fotocamera", "Sensibilité Caméra", "Kamera-Empfindlichkeit", "Ευαισθησία Κάμερας",
            "Чувствительность камеры", "镜头灵敏度", "鏡頭靈敏度", "Sensibilidad de Cámara", "Sensibilidade da Câmera", "カメラ感度", "카메라 감도");
        Reg(l, "SET_CAM_DIST",
            "Kamera Uzaklığı", "Camera Distance", "Distanza Fotocamera", "Distance Caméra", "Kamera-Distanz", "Απόσταση Κάμερας",
            "Дистанция камеры", "镜头距离", "鏡頭距離", "Distancia de Cámara", "Distância da Câmera", "カメラ距離", "카메라 거리");
        Reg(l, "BTN_RESET_DEFAULTS",
            "VARSAYILANLARA SIFIRLA", "RESET TO DEFAULTS", "RIPRISTINA PREDEFINITI", "RÉINITIALISER", "ZURÜCKSETZEN", "ΕΠΑΝΑΦΟΡΑ",
            "ПО УМОЛЧАНИЮ", "恢复默认设置", "恢復預設設定", "RESTABLECER", "RESTAURAR PADRÕES", "初期設定に戻す", "기본값으로 초기화");
    }

    public static string Get(string key)
    {
        Init();
        if (string.IsNullOrEmpty(key)) return "";

        if (dictionary.TryGetValue(key, out string val))
        {
            if (key == "LANG_NAME" && !CanRenderTextWithCurrentFonts(val))
            {
                return CurrentLanguage switch
                {
                    "GR" => "ELLINIKA (GREEK)",
                    "RU" => "RUSSKIY (RUSSIAN)",
                    "ZH_CN" => "CHINESE (SIMPLIFIED)",
                    "ZH_TW" => "CHINESE (TRADITIONAL)",
                    "JA" => "NIHONGO (JAPANESE)",
                    "KO" => "HANGUGEO (KOREAN)",
                    _ => val
                };
            }

            if (!CanRenderTextWithCurrentFonts(val) && englishFallbackDictionary.TryGetValue(key, out string engVal))
            {
                return engVal;
            }
            return val;
        }
        return key;
    }

    public static string Get(string key, params object[] args)
    {
        string pattern = Get(key);
        try { return string.Format(pattern, args); }
        catch { return pattern; }
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Tools/ChaosAndChance/2. Sahnedeki Tüm Yazıları Default TMP Fontuna Güncelle", false, 11)]
    public static void ApplyDefaultFontToAllSceneTexts()
    {
        TMP_FontAsset defaultFont = TMP_Settings.defaultFontAsset;
        if (defaultFont == null)
        {
            Debug.LogError("[Font Güncelleyici] Edit > Project Settings > TextMeshPro > Default Font Asset kutusu boş! Lütfen önce .sdf fontunu oraya sürükle.");
            return;
        }

        TMP_Text[] allTexts = UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        int updatedCount = 0;

        foreach (TMP_Text t in allTexts)
        {
            if (t == null) continue;
            UnityEditor.Undo.RecordObject(t, "Update TMP Font");
            t.font = defaultFont;
            t.SetAllDirty();
            UnityEditor.EditorUtility.SetDirty(t);
            updatedCount++;
        }

        UnityEditor.SceneManagement.EditorSceneManager.MarkAllScenesDirty();
        Debug.Log($"[Font Güncelleyici] Harika! Sahnedeki toplam {updatedCount} adet yazı '{defaultFont.name}' fontuna kalıcı olarak geçirildi!");
    }
#endif
}
