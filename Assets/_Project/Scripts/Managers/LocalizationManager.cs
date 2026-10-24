using System;
using System.Collections.Generic;
using UnityEngine;

public static class LocalizationManager
{
    public static readonly string[] SupportedLanguages = { "TR", "EN", "IT", "FR", "DE", "GR" };

    public static string CurrentLanguage = "TR";
    public static Action OnLanguageChanged;

    private static readonly Dictionary<string, string> dictionary = new Dictionary<string, string>();
    private static bool isInitialized = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Init()
    {
        if (isInitialized) return;
        isInitialized = true;

        if (PlayerPrefs.HasKey("SelectedLanguage"))
        {
            CurrentLanguage = PlayerPrefs.GetString("SelectedLanguage", "TR");
        }
        else
        {
            CurrentLanguage = DetectSystemLanguage();
            PlayerPrefs.SetString("SelectedLanguage", CurrentLanguage);
        }

        LoadLanguage(CurrentLanguage);
    }

    public static void SetLanguage(string langCode)
    {
        if (string.IsNullOrEmpty(langCode)) return;

        CurrentLanguage = langCode.ToUpperInvariant();
        PlayerPrefs.SetString("SelectedLanguage", CurrentLanguage);
        PlayerPrefs.Save();

        LoadLanguage(CurrentLanguage);
        OnLanguageChanged?.Invoke();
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

    public static void ToggleLanguage()
    {
        NextLanguage();
    }

    private static string DetectSystemLanguage()
    {
        return Application.systemLanguage switch
        {
            SystemLanguage.Turkish => "TR",
            SystemLanguage.Italian => "IT",
            SystemLanguage.French => "FR",
            SystemLanguage.German => "DE",
            SystemLanguage.Greek => "GR",
            _ => "EN"
        };
    }

    private static void LoadLanguage(string langCode)
    {
        dictionary.Clear();

        if (langCode != "EN")
        {
            FillLanguageData("EN");
        }

        FillLanguageData(langCode);
    }

    private static void Add(string key, string value)
    {
        dictionary[key] = value;
    }

    private static void FillLanguageData(string langCode)
    {
        if (langCode == "TR")
        {
            Add("LANG_NAME", "TÜRKÇE");
            Add("BTN_SETTINGS", "AYARLAR");
            Add("LBL_LANGUAGE", "DİL");

            Add("BTN_SINGLEPLAYER", "TEK OYUNCULU");
            Add("BTN_MULTIPLAYER", "ÇOK OYUNCULU");
            Add("BTN_QUIT", "ÇIKIŞ");
            Add("BTN_2PLAYERS", "2 Kişi");
            Add("BTN_3PLAYERS", "3 Kişi");
            Add("BTN_4PLAYERS", "4 Kişi");
            Add("BTN_PRIVACY", "GİZLİLİK");
            Add("BTN_INVITE", "+ Arkadaş Davet Et");
            Add("BTN_READY", "HAZIR OL");
            Add("BTN_READY_CANCEL", "HAZIRSIN (İptal)");
            Add("BTN_START_GAME", "OYUNU BAŞLAT");
            Add("BTN_BACK", "GERİ DÖN");
            Add("BTN_CHAR_FAST", "HIZLI SEÇ");
            Add("BTN_CHAR_TANK", "TANK SEÇ");
            Add("BTN_CONFIRM_CHAR", "SEÇ");
            Add("BTN_CLOSE_PREVIEW", "KAPAT");

            Add("LOBBY_SINGLEPLAYER_INFO", "MOD: TEK OYUNCULU (Karakterini seç ve başla)");
            Add("PRIVACY_FRIENDS", "Sadece Arkadaşlar");
            Add("PRIVACY_PUBLIC", "Herkese Açık");
            Add("LOBBY_ROOM_FULL", "<color=green>(Oda Tam Dolu! Hazır olup başlatabilirsin)</color>");
            Add("LOBBY_WAITING_PLAYERS", "<color=yellow>(Başlamak için {0} oyuncunun daha odaya girmesi bekleniyor!)</color>");
            Add("LOBBY_SELECT_CHAR_PROMPT", "<color=orange>(Lütfen bir karakter seçin!)</color>");
            Add("LOBBY_STATUS_FORMAT", "ODA KAPASİTESİ: {0} Kişilik | GİZLİLİK: {1}\nODADAKİ OYUNCULAR: {2} / {0} {3}");

            Add("CHAR_INFO_FORMAT", "<b>{0}</b>\n{1}\n\nCan: {2} | Hız: {3} | Zıplama: {4} | Hasar Çarpanı: x{5}");
            Add("CHAR_FAST_NAME", "Muzcu");
            Add("CHAR_FAST_DESC", "Çok hızlı koşar ve çeviktir.");
            Add("CHAR_TANK_NAME", "Tank");
            Add("CHAR_TANK_DESC", "Yavaş ama çok yüksek cana sahiptir.");
            Add("CHAR_ARCH_NAME", "Arkeolog");
            Add("CHAR_ARCH_DESC", "Kemik atar ve kemik kırar bir tarihçi.");

            Add("UI_SHARED_GOLD", "ORTAK KASA: {0}");
            Add("ITEM_ORBIT_SHIELD", "Yörünge Kalkanı");
            Add("STORE_ALREADY_OWNED", "[Zaten Sahipsin]\n<color=red>{0}</color>");
            Add("STORE_BUY_PROMPT", "[E] {0} Al\n<color=yellow>{1} Altın</color>");
            Add("STORE_SOLD_OUT", "<color=gray>TÜKENDİ</color>");
        }
        else if (langCode == "EN")
        {
            Add("LANG_NAME", "ENGLISH");
            Add("BTN_SETTINGS", "SETTINGS");
            Add("LBL_LANGUAGE", "LANGUAGE");

            Add("BTN_SINGLEPLAYER", "SINGLEPLAYER");
            Add("BTN_MULTIPLAYER", "MULTIPLAYER");
            Add("BTN_QUIT", "QUIT");
            Add("BTN_2PLAYERS", "2 Players");
            Add("BTN_3PLAYERS", "3 Players");
            Add("BTN_4PLAYERS", "4 Players");
            Add("BTN_PRIVACY", "PRIVACY");
            Add("BTN_INVITE", "+ Invite Friend");
            Add("BTN_READY", "READY UP");
            Add("BTN_READY_CANCEL", "READY (Cancel)");
            Add("BTN_START_GAME", "START GAME");
            Add("BTN_BACK", "BACK");
            Add("BTN_CHAR_FAST", "SELECT FAST");
            Add("BTN_CHAR_TANK", "SELECT TANK");
            Add("BTN_CONFIRM_CHAR", "SELECT");
            Add("BTN_CLOSE_PREVIEW", "CLOSE");

            Add("LOBBY_SINGLEPLAYER_INFO", "MODE: SINGLEPLAYER (Select your character and start)");
            Add("PRIVACY_FRIENDS", "Friends Only");
            Add("PRIVACY_PUBLIC", "Public");
            Add("LOBBY_ROOM_FULL", "<color=green>(Room Full! Ready up to start)</color>");
            Add("LOBBY_WAITING_PLAYERS", "<color=yellow>(Waiting for {0} more player(s) to join!)</color>");
            Add("LOBBY_SELECT_CHAR_PROMPT", "<color=orange>(Please select a character!)</color>");
            Add("LOBBY_STATUS_FORMAT", "ROOM CAPACITY: {0} Players | PRIVACY: {1}\nPLAYERS IN LOBBY: {2} / {0} {3}");

            Add("CHAR_INFO_FORMAT", "<b>{0}</b>\n{1}\n\nHP: {2} | Speed: {3} | Jump: {4} | Damage Mult: x{5}");
            Add("CHAR_FAST_NAME", "Bananaman");
            Add("CHAR_FAST_DESC", "Runs very fast and agile.");
            Add("CHAR_TANK_NAME", "Juggernaut");
            Add("CHAR_TANK_DESC", "Slow movement but massive health pool.");
            Add("CHAR_ARCH_NAME", "Archaeologist");
            Add("CHAR_ARCH_DESC", "A bone-throwing, bone-breaking historian.");

            Add("UI_SHARED_GOLD", "SHARED GOLD: {0}");
            Add("ITEM_ORBIT_SHIELD", "Orbit Shield");
            Add("STORE_ALREADY_OWNED", "[Already Owned]\n<color=red>{0}</color>");
            Add("STORE_BUY_PROMPT", "[E] Buy {0}\n<color=yellow>{1} Gold</color>");
            Add("STORE_SOLD_OUT", "<color=gray>SOLD OUT</color>");
        }
        else if (langCode == "IT")
        {
            Add("LANG_NAME", "ITALIANO");
            Add("BTN_SETTINGS", "IMPOSTAZIONI");
            Add("LBL_LANGUAGE", "LINGUA");

            Add("BTN_SINGLEPLAYER", "GIOCATORE SINGOLO");
            Add("BTN_MULTIPLAYER", "MULTIGIOCATORE");
            Add("BTN_QUIT", "ESCI");
            Add("BTN_2PLAYERS", "2 Giocatori");
            Add("BTN_3PLAYERS", "3 Giocatori");
            Add("BTN_4PLAYERS", "4 Giocatori");
            Add("BTN_PRIVACY", "PRIVACY");
            Add("BTN_INVITE", "+ Invita Amico");
            Add("BTN_READY", "PRONTO");
            Add("BTN_READY_CANCEL", "PRONTO (Annulla)");
            Add("BTN_START_GAME", "AVVIA PARTITA");
            Add("BTN_BACK", "INDIETRO");
            Add("BTN_CHAR_FAST", "SCEGLI VELOCE");
            Add("BTN_CHAR_TANK", "SCEGLI TANK");
            Add("BTN_CONFIRM_CHAR", "SCEGLI");
            Add("BTN_CLOSE_PREVIEW", "CHIUDI");

            Add("LOBBY_SINGLEPLAYER_INFO", "MODALITÀ: SINGOLO (Scegli il personaggio e inizia)");
            Add("PRIVACY_FRIENDS", "Solo Amici");
            Add("PRIVACY_PUBLIC", "Pubblico");
            Add("LOBBY_ROOM_FULL", "<color=green>(Stanza Piena! Metti pronto per iniziare)</color>");
            Add("LOBBY_WAITING_PLAYERS", "<color=yellow>(In attesa di altri {0} giocatori!)</color>");
            Add("LOBBY_SELECT_CHAR_PROMPT", "<color=orange>(Scegli un personaggio!)</color>");
            Add("LOBBY_STATUS_FORMAT", "CAPACITÀ STANZA: {0} | PRIVACY: {1}\nGIOCATORI: {2} / {0} {3}");

            Add("CHAR_INFO_FORMAT", "<b>{0}</b>\n{1}\n\nPS: {2} | Velocità: {3} | Salto: {4} | Danno: x{5}");
            Add("CHAR_FAST_NAME", "Uomo Banana");
            Add("CHAR_FAST_DESC", "Corre molto veloce ed è agile.");
            Add("CHAR_TANK_NAME", "Corazzato");
            Add("CHAR_TANK_DESC", "Lento ma con enormi punti salute.");
            Add("CHAR_ARCH_NAME", "Archeologo");
            Add("CHAR_ARCH_DESC", "Uno storico che lancia e spezza ossa.");

            Add("UI_SHARED_GOLD", "ORO CONDIVISO: {0}");
            Add("ITEM_ORBIT_SHIELD", "Scudo Orbitale");
            Add("STORE_ALREADY_OWNED", "[Già Posseduto]\n<color=red>{0}</color>");
            Add("STORE_BUY_PROMPT", "[E] Compra {0}\n<color=yellow>{1} Oro</color>");
            Add("STORE_SOLD_OUT", "<color=gray>ESAURITO</color>");
        }
        else if (langCode == "FR")
        {
            Add("LANG_NAME", "FRANÇAIS");
            Add("BTN_SETTINGS", "PARAMÈTRES");
            Add("LBL_LANGUAGE", "LANGUE");

            Add("BTN_SINGLEPLAYER", "SOLO");
            Add("BTN_MULTIPLAYER", "MULTIJOUEUR");
            Add("BTN_QUIT", "QUITTER");
            Add("BTN_2PLAYERS", "2 Joueurs");
            Add("BTN_3PLAYERS", "3 Joueurs");
            Add("BTN_4PLAYERS", "4 Joueurs");
            Add("BTN_PRIVACY", "CONFIDENTIALITÉ");
            Add("BTN_INVITE", "+ Inviter un Ami");
            Add("BTN_READY", "PRÊT");
            Add("BTN_READY_CANCEL", "PRÊT (Annuler)");
            Add("BTN_START_GAME", "LANCER LA PARTIE");
            Add("BTN_BACK", "RETOUR");
            Add("BTN_CHAR_FAST", "CHOISIR RAPIDE");
            Add("BTN_CHAR_TANK", "CHOISIR TANK");
            Add("BTN_CONFIRM_CHAR", "CHOISIR");
            Add("BTN_CLOSE_PREVIEW", "FERMER");

            Add("LOBBY_SINGLEPLAYER_INFO", "MODE : SOLO (Choisissez votre personnage)");
            Add("PRIVACY_FRIENDS", "Amis Seulement");
            Add("PRIVACY_PUBLIC", "Public");
            Add("LOBBY_ROOM_FULL", "<color=green>(Salle Pleine ! Soyez prêt pour lancer)</color>");
            Add("LOBBY_WAITING_PLAYERS", "<color=yellow>(En attente de {0} autre(s) joueur(s) !)</color>");
            Add("LOBBY_SELECT_CHAR_PROMPT", "<color=orange>(Veuillez choisir un personnage !)</color>");
            Add("LOBBY_STATUS_FORMAT", "CAPACITÉ : {0} Joueurs | CONFIDENTIALITÉ : {1}\nJOUEURS : {2} / {0} {3}");

            Add("CHAR_INFO_FORMAT", "<b>{0}</b>\n{1}\n\nPV : {2} | Vitesse : {3} | Saut : {4} | Dégâts : x{5}");
            Add("CHAR_FAST_NAME", "Homme-Banane");
            Add("CHAR_FAST_DESC", "Court très vite et très agile.");
            Add("CHAR_TANK_NAME", "Colosse");
            Add("CHAR_TANK_DESC", "Lent mais possède énormément de vie.");
            Add("CHAR_ARCH_NAME", "Archéologue");
            Add("CHAR_ARCH_DESC", "Un historien qui lance et brise des os.");

            Add("UI_SHARED_GOLD", "OR PARTAGÉ : {0}");
            Add("ITEM_ORBIT_SHIELD", "Bouclier Orbital");
            Add("STORE_ALREADY_OWNED", "[Déjà Possédé]\n<color=red>{0}</color>");
            Add("STORE_BUY_PROMPT", "[E] Acheter {0}\n<color=yellow>{1} Or</color>");
            Add("STORE_SOLD_OUT", "<color=gray>ÉPUISÉ</color>");
        }
        else if (langCode == "DE")
        {
            Add("LANG_NAME", "DEUTSCH");
            Add("BTN_SETTINGS", "EINSTELLUNGEN");
            Add("LBL_LANGUAGE", "SPRACHE");

            Add("BTN_SINGLEPLAYER", "EINZELSPIELER");
            Add("BTN_MULTIPLAYER", "MEHRSPIELER");
            Add("BTN_QUIT", "BEENDEN");
            Add("BTN_2PLAYERS", "2 Spieler");
            Add("BTN_3PLAYERS", "3 Spieler");
            Add("BTN_4PLAYERS", "4 Spieler");
            Add("BTN_PRIVACY", "PRIVATSPHÄRE");
            Add("BTN_INVITE", "+ Freund Einladen");
            Add("BTN_READY", "BEREIT");
            Add("BTN_READY_CANCEL", "BEREIT (Abbrechen)");
            Add("BTN_START_GAME", "SPIEL STARTEN");
            Add("BTN_BACK", "ZURÜCK");
            Add("BTN_CHAR_FAST", "SCHNELL WÄHLEN");
            Add("BTN_CHAR_TANK", "TANK WÄHLEN");
            Add("BTN_CONFIRM_CHAR", "WÄHLEN");
            Add("BTN_CLOSE_PREVIEW", "SCHLIESSEN");

            Add("LOBBY_SINGLEPLAYER_INFO", "MODUS: EINZELSPIELER (Charakter wählen und starten)");
            Add("PRIVACY_FRIENDS", "Nur Freunde");
            Add("PRIVACY_PUBLIC", "Öffentlich");
            Add("LOBBY_ROOM_FULL", "<color=green>(Raum Voll! Bereit machen zum Starten)</color>");
            Add("LOBBY_WAITING_PLAYERS", "<color=yellow>(Warte auf {0} weitere(n) Spieler!)</color>");
            Add("LOBBY_SELECT_CHAR_PROMPT", "<color=orange>(Bitte wähle einen Charakter!)</color>");
            Add("LOBBY_STATUS_FORMAT", "KAPAZITÄT: {0} Spieler | PRIVATSPHÄRE: {1}\nSPIELER: {2} / {0} {3}");

            Add("CHAR_INFO_FORMAT", "<b>{0}</b>\n{1}\n\nLP: {2} | Tempo: {3} | Sprung: {4} | Schaden: x{5}");
            Add("CHAR_FAST_NAME", "Bananenmann");
            Add("CHAR_FAST_DESC", "Läuft extrem schnell und wendig.");
            Add("CHAR_TANK_NAME", "Koloss");
            Add("CHAR_TANK_DESC", "Langsam, aber riesiger Lebensvorrat.");
            Add("CHAR_ARCH_NAME", "Archäologe");
            Add("CHAR_ARCH_DESC", "Ein knochenwerfender, knochenbrechender Historiker.");

            Add("UI_SHARED_GOLD", "GETEILTES GOLD: {0}");
            Add("ITEM_ORBIT_SHIELD", "Orbitalschild");
            Add("STORE_ALREADY_OWNED", "[Bereits im Besitz]\n<color=red>{0}</color>");
            Add("STORE_BUY_PROMPT", "[E] {0} Kaufen\n<color=yellow>{1} Gold</color>");
            Add("STORE_SOLD_OUT", "<color=gray>AUSVERKAUFT</color>");
        }
        else if (langCode == "GR")
        {
            Add("LANG_NAME", "ΕΛΛΗΝΙΚΑ");
            Add("BTN_SETTINGS", "ΡΥΘΜΙΣΕΙΣ");
            Add("LBL_LANGUAGE", "ΓΛΩΣΣΑ");

            Add("BTN_SINGLEPLAYER", "ΕΝΑΣ ΠΑΙΚΤΗΣ");
            Add("BTN_MULTIPLAYER", "ΠΟΛΛΟΙ ΠΑΙΚΤΕΣ");
            Add("BTN_QUIT", "ΕΞΟΔΟΣ");
            Add("BTN_2PLAYERS", "2 Παίκτες");
            Add("BTN_3PLAYERS", "3 Παίκτες");
            Add("BTN_4PLAYERS", "4 Παίκτες");
            Add("BTN_PRIVACY", "ΑΠΟΡΡΗΤΟ");
            Add("BTN_INVITE", "+ Πρόσκληση Φίλου");
            Add("BTN_READY", "ΕΤΟΙΜΟΣ");
            Add("BTN_READY_CANCEL", "ΕΤΟΙΜΟΣ (Ακύρωση)");
            Add("BTN_START_GAME", "ΕΝΑΡΞΗ ΠΑΙΧΝΙΔΙΟΥ");
            Add("BTN_BACK", "ΠΙΣΩ");
            Add("BTN_CHAR_FAST", "ΕΠΙΛΟΓΗ ΓΡΗΓΟΡΟΥ");
            Add("BTN_CHAR_TANK", "ΕΠΙΛΟΓΗ ΤΑΝΚ");
            Add("BTN_CONFIRM_CHAR", "ΕΠΙΛΟΓΗ");
            Add("BTN_CLOSE_PREVIEW", "ΚΛΕΙΣΙΜΟ");

            Add("LOBBY_SINGLEPLAYER_INFO", "ΛΕΙΤΟΥΡΓΙΑ: ΕΝΑΣ ΠΑΙΚΤΗΣ (Επιλέξτε χαρακτήρα)");
            Add("PRIVACY_FRIENDS", "Μόνο Φίλοι");
            Add("PRIVACY_PUBLIC", "Δημόσιο");
            Add("LOBBY_ROOM_FULL", "<color=green>(Το δωμάτιο γέμισε! Πατήστε Έτοιμος)</color>");
            Add("LOBBY_WAITING_PLAYERS", "<color=yellow>(Αναμονή για {0} ακόμη παίκτες!)</color>");
            Add("LOBBY_SELECT_CHAR_PROMPT", "<color=orange>(Επιλέξτε έναν χαρακτήρα!)</color>");
            Add("LOBBY_STATUS_FORMAT", "ΧΩΡΗΤΙΚΟΤΗΤΑ: {0} | ΑΠΟΡΡΗΤΟ: {1}\nΠΑΙΚΤΕΣ: {2} / {0} {3}");

            Add("CHAR_INFO_FORMAT", "<b>{0}</b>\n{1}\n\nΖωή: {2} | Ταχύτητα: {3} | Άλμα: {4} | Ζημιά: x{5}");
            Add("CHAR_FAST_NAME", "Μπανανοάνθρωπος");
            Add("CHAR_FAST_DESC", "Τρέχει πολύ γρήγορα και ευέλικτα.");
            Add("CHAR_TANK_NAME", "Γίγαντας");
            Add("CHAR_TANK_DESC", "Αργός αλλά με τεράστια ζωή.");
            Add("CHAR_ARCH_NAME", "Αρχαιολόγος");
            Add("CHAR_ARCH_DESC", "Ένας ιστορικός που πετάει και σπάει κόκαλα.");

            Add("UI_SHARED_GOLD", "ΚΟΙΝΟΧΡΗΣΤΟΣ ΧΡΥΣΟΣ: {0}");
            Add("ITEM_ORBIT_SHIELD", "Τροχιακή Ασπίδα");
            Add("STORE_ALREADY_OWNED", "[Το Έχετε Ήδη]\n<color=red>{0}</color>");
            Add("STORE_BUY_PROMPT", "[E] Αγορά {0}\n<color=yellow>{1} Χρυσός</color>");
            Add("STORE_SOLD_OUT", "<color=gray>ΕΞΑΝΤΛΗΘΗΚΕ</color>");
        }
    }

    public static string Get(string key)
    {
        Init();
        if (string.IsNullOrEmpty(key)) return "";

        if (dictionary.TryGetValue(key, out string val))
            return val;

        return key;
    }

    public static string Get(string key, params object[] args)
    {
        string pattern = Get(key);
        try
        {
            return string.Format(pattern, args);
        }
        catch
        {
            return pattern;
        }
    }
}