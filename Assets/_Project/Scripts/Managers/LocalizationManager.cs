using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using TMPro;

public static class LocalizationManager
{
    public static readonly string[] SupportedLanguages =
    {
        "TR", "EN", "IT", "FR", "DE", "GR",
        "RU", "ZH_CN", "ZH_TW", "ES", "PT", "JA", "KO"
    };

    public static string CurrentLanguage = "TR";
    public static Action OnLanguageChanged;

    private static readonly Dictionary<string, string> dictionary = new Dictionary<string, string>();
    private static bool isInitialized = false;
    private static bool fallbackFontsInitialized = false;
    private static readonly List<TMP_FontAsset> runtimeFallbackFonts = new List<TMP_FontAsset>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Init()
    {
        if (isInitialized) return;
        isInitialized = true;

        EnsureGlobalTMPFallbackFonts();

        if (PlayerPrefs.HasKey("SelectedLanguage"))
        {
            CurrentLanguage = PlayerPrefs.GetString("SelectedLanguage", "TR");
            if (Array.IndexOf(SupportedLanguages, CurrentLanguage) < 0)
                CurrentLanguage = "TR";
        }
        else
        {
            CurrentLanguage = DetectSystemLanguage();
            PlayerPrefs.SetString("SelectedLanguage", CurrentLanguage);
        }

        LoadLanguage(CurrentLanguage);
    }

    public static void EnsureGlobalTMPFallbackFonts()
    {
        if (fallbackFontsInitialized || !Application.isPlaying) return;
        fallbackFontsInitialized = true;

        try
        {
            string[] targetFilePrefixes =
            {
                "msyh", "msjh", "simsun", "simhei", "deng",
                "malgun", "msgothic", "yugoth", "meiryo", "gulim",
                "pingfang", "hiragino", "applesdgothic"
            };

            string[] osFontPaths = Font.GetPathsToOSFonts();
            HashSet<string> addedCategories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string prefix in targetFilePrefixes)
            {
                for (int i = 0; i < osFontPaths.Length; i++)
                {
                    string path = osFontPaths[i];
                    if (string.IsNullOrEmpty(path)) continue;

                    string fileName = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                    if (fileName.StartsWith(prefix) && !fileName.EndsWith("bd") && !fileName.EndsWith("bi") && !fileName.EndsWith("l"))
                    {
                        if (addedCategories.Contains(prefix)) break;

                        Font fileFont = new Font(path);
                        if (TryRegisterDynamicFallbackFont(fileFont, $"CJK_File_{fileName}"))
                        {
                            addedCategories.Add(prefix);
                            break;
                        }
                    }
                }
            }

            string[] osKeywords =
            {
                "Microsoft YaHei", "Microsoft JhengHei", "SimSun", "SimHei",
                "Malgun Gothic", "Yu Gothic", "MS Gothic", "Meiryo",
                "PingFang", "Hiragino Sans", "Apple SD Gothic"
            };

            string[] installedNames = Font.GetOSInstalledFontNames();
            foreach (string keyword in osKeywords)
            {
                for (int i = 0; i < installedNames.Length; i++)
                {
                    string inst = installedNames[i];
                    if (string.IsNullOrEmpty(inst)) continue;

                    if (inst.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0 &&
                        inst.IndexOf("Bold", StringComparison.OrdinalIgnoreCase) < 0 &&
                        inst.IndexOf("Kalın", StringComparison.OrdinalIgnoreCase) < 0 &&
                        inst.IndexOf("Light", StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        Font dynFont = Font.CreateDynamicFontFromOSFont(inst, 36);
                        if (TryRegisterDynamicFallbackFont(dynFont, $"CJK_OS_{keyword}"))
                        {
                            break;
                        }
                    }
                }
            }
        }
        catch { }
    }

    private static bool TryRegisterDynamicFallbackFont(Font sourceFont, string assetName)
    {
        if (sourceFont == null) return false;

        try
        {
            TMP_FontAsset tmpFallback = TMP_FontAsset.CreateFontAsset(
                sourceFont, 36, 4, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);

            if (tmpFallback == null)
                tmpFallback = TMP_FontAsset.CreateFontAsset(sourceFont);

            if (tmpFallback == null) return false;

            tmpFallback.name = assetName;
            tmpFallback.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            tmpFallback.isMultiAtlasTexturesEnabled = true;
            tmpFallback.TryAddCharacters("简体中文繁體中文日本語한국어语言語言言語언어返回設定设置설정");

            runtimeFallbackFonts.Add(tmpFallback);

            if (TMP_Settings.fallbackFontAssets != null && !TMP_Settings.fallbackFontAssets.Contains(tmpFallback))
            {
                TMP_Settings.fallbackFontAssets.Add(tmpFallback);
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
        if (!Application.isPlaying || runtimeFallbackFonts.Count == 0) return;

        StringBuilder sb = new StringBuilder(2048);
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
            if (fb != null)
            {
                fb.TryAddCharacters(allChars);
            }
        }
    }

    public static void EnsureFontSupportForText(TMP_Text textComponent)
    {
        if (textComponent == null || !Application.isPlaying) return;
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
                if (fb != null && !font.fallbackFontAssetTable.Contains(fb))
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
        if (langCode != "EN") FillLanguageData("EN");
        FillLanguageData(langCode);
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
        Reg(l, "LANG_NAME",
            "TÜRKÇE", "ENGLISH", "ITALIANO", "FRANÇAIS", "DEUTSCH", "ΕΛΛΗΝΙΚΑ",
            "РУССКИЙ", "简体中文", "繁體中文", "ESPAÑOL", "PORTUGUÊS", "日本語", "한국어");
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
            "ODA KUR", "CREATE ROOM", "CREA STANZA", "CRÉER SALON", "RAUM ERSTELLEN", "ΔΗΜΙΟΥΡΓΙΑ ΔΩΜΑΤΙΟΥ",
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
            "Büyücü", "Magician", "Mago", "Magicien", "Magier", "Μάγος",
            "Маг", "法师", "法師", "Mago", "Mago", "メイジ", "마법사");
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

        // Oyun İçi Altın, Boss ve Güvenli Bölge
        Reg(l, "UI_PERSONAL_GOLD",
            "ALTINIM: {0}", "MY GOLD: {0}", "MIO ORO: {0}", "MON OR : {0}", "MEIN GOLD: {0}", "Ο ΧΡΥΣΟΣ ΜΟΥ: {0}",
            "МОЕ ЗОЛОТО: {0}", "我的金币: {0}", "我的金幣: {0}", "MI ORO: {0}", "MEU OURO: {0}", "所持ゴールド: {0}", "내 골드: {0}");
        Reg(l, "UI_SHARED_GOLD",
            "ORTAK KASA: {0}", "SHARED GOLD: {0}", "ORO CONDIVISO: {0}", "OR PARTAGÉ : {0}", "GETEILTES GOLD: {0}", "ΚΟΙΝΟΧΡΗΣΤΟΣ ΧΡΥΣΟΣ: {0}",
            "ОБЩЕЕ ЗОЛОТО: {0}", "共享金币: {0}", "共享金幣: {0}", "ORO COMPARTIDO: {0}", "OURO COMPARTILHADO: {0}", "共有ゴールド: {0}", "공유 골드: {0}");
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
            "<color=gray>TÜKENDİ</color>", "<color=gray>SOLD OUT</color>", "<color=gray>ESAURITO</color>", "<color=gray>ÉPUISÉ</color>", "<color=gray>AUSVERKAUFT</color>", "<color=gray>ΕΞΑΝΤΛΗΘΗΚΕ</color>",
            "<color=gray>ПРОДАНО</color>", "<color=gray>已售罄</color>", "<color=gray>已售罄</color>", "<color=gray>AGOTADO</color>", "<color=gray>ESGOTADO</color>", "<color=gray>売り切れ</color>", "<color=gray>품절</color>");
        Reg(l, "UI_SAFEZONE_TIMER",
            "GÜVENLİ MARKET SÜRESİ: {0}", "SAFE MARKET TIME: {0}", "TEMPO MERCATO SICURO: {0}", "TEMPS MARCHÉ SÛR : {0}", "SICHERE MARKTZEIT: {0}", "ΧΡΟΝΟΣ ΑΣΦΑΛΟΥΣ ΑΓΟΡΑΣ: {0}",
            "ВРЕМЯ В МАГАЗИНЕ: {0}", "安全商店时间: {0}", "安全商店時間: {0}", "TIEMPO EN TIENDA: {0}", "TEMPO NA LOJA: {0}", "安全ショップ時間: {0}", "안전 상점 시간: {0}");
        Reg(l, "UI_SAFEZONE_OVERTIME",
            "SÜRE DOLDU! ALANDAN ÇIK! (-{0} CAN/SN)", "TIME EXPIRED! LEAVE ZONE! (-{0} HP/S)", "TEMPO SCADUTO! ESCI DALLA ZONA! (-{0} PS/S)", "TEMPS ÉCOULÉ ! SORTEZ ! (-{0} PV/S)", "ZEIT ABGELAUFEN! ZONE VERLASSEN! (-{0} LP/S)", "ΤΕΛΟΣ ΧΡΟΝΟΥ! ΦΥΓΕΤΕ! (-{0} ΖΩΗ/Δ)",
            "ВРЕМЯ ВЫШЛО! ПОКИНЬТЕ ЗОНУ! (-{0} ОЗ/С)", "时间到！离开安全区！(-{0} 生命/秒)", "時間到！離開安全區！(-{0} 生命/秒)", "¡TIEMPO AGOTADO! ¡SAL DE LA ZONA! (-{0} PS/S)", "TEMPO ESGOTADO! SAIA DA ZONA! (-{0} PV/S)", "時間切れ！エリアから出ろ！(-{0} HP/秒)", "시간 초과! 구역을 벗어나세요! (-{0} HP/초)");

        // Mağaza 3B Hologram Metinleri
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

        // TAB Ekranı Metinleri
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
            "Скорость движения", "移动速度", "移動速度", "Velocidad de Movimiento", "Velocidade de Movimento", "移動速度", "이동 속도");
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

        // Co-op Canlandırma (Revive), Spectator ve Game Over (13 Dil)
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
    }

    public static string Get(string key)
    {
        Init();
        if (string.IsNullOrEmpty(key)) return "";
        return dictionary.TryGetValue(key, out string val) ? val : key;
    }

    public static string Get(string key, params object[] args)
    {
        string pattern = Get(key);
        try { return string.Format(pattern, args); }
        catch { return pattern; }
    }
}