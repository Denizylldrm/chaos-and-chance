public static partial class LocalizationManager
{
    private static void FillAchievementLanguageData(string language)
    {
        Reg(language, "BTN_ACHIEVEMENTS",
            "BAŞARIMLAR", "ACHIEVEMENTS", "OBIETTIVI", "SUCCÈS", "ERFOLGE", "ΕΠΙΤΕΥΓΜΑΤΑ",
            "ДОСТИЖЕНИЯ", "成就", "成就", "LOGROS", "CONQUISTAS", "実績", "도전 과제");

        Reg(language, "ACH_UI_NAME",
            "Başarımlar", "Achievements", "Obiettivi", "Succès", "Erfolge", "Επιτεύγματα",
            "Достижения", "成就", "成就", "Logros", "Conquistas", "実績", "도전 과제");

        Reg(language, "ACH_UI_UNLOCK_TOAST",
            "Başarım açıldı", "Achievement unlocked", "Obiettivo sbloccato", "Succès débloqué", "Erfolg freigeschaltet", "Το επίτευγμα ξεκλειδώθηκε",
            "Достижение получено", "成就已解锁", "成就已解鎖", "Logro desbloqueado", "Conquista desbloqueada", "実績解除", "도전 과제 달성");

        Reg(language, "ACH_UI_CLOSE",
            "Kapat", "Close", "Chiudi", "Fermer", "Schließen", "Κλείσιμο",
            "Закрыть", "关闭", "關閉", "Cerrar", "Fechar", "閉じる", "닫기");

        Reg(language, "ACH_UI_EARNED",
            "Kazanıldı", "Earned", "Ottenuto", "Obtenu", "Erreicht", "Κερδήθηκε",
            "Получено", "已达成", "已達成", "Conseguido", "Conquistada", "獲得済み", "달성");

        Reg(language, "ACH_UI_LOCKED",
            "Kilitli", "Locked", "Bloccato", "Verrouillé", "Gesperrt", "Κλειδωμένο",
            "Закрыто", "未解锁", "未解鎖", "Bloqueado", "Bloqueada", "未解除", "잠김");

        Reg(language, "ACH_UI_SUMMARY",
            "{0} / {1} kazanıldı", "{0} / {1} earned", "{0} / {1} ottenuti", "{0} / {1} obtenus", "{0} / {1} erreicht", "{0} / {1} κερδήθηκαν",
            "Получено {0} из {1}", "已达成 {0}/{1}", "已達成 {0}/{1}", "{0} de {1} conseguidos", "{0} de {1} conquistadas", "{0} / {1} 獲得", "{0} / {1} 달성");

        Reg(language, "ACH_UI_PROGRESS",
            "{0} / {1}", "{0} / {1}", "{0} / {1}", "{0} / {1}", "{0} / {1}", "{0} / {1}",
            "{0} / {1}", "{0}/{1}", "{0}/{1}", "{0} / {1}", "{0} / {1}", "{0} / {1}", "{0} / {1}");

        Reg(language, "ACH_UI_MINUTES",
            "{0} / {1} dk", "{0} / {1} min", "{0} / {1} min", "{0} / {1} min", "{0} / {1} Min.", "{0} / {1} λεπ.",
            "{0} / {1} мин", "{0}/{1} 分钟", "{0}/{1} 分鐘", "{0} / {1} min", "{0} / {1} min", "{0} / {1} 分", "{0} / {1}분");

        Reg(language, "ACH_TITLE_FIRST_STEP",
            "İlk Adım", "First Step", "Primo passo", "Premier pas", "Erster Schritt", "Πρώτο βήμα",
            "Первый шаг", "第一步", "第一步", "Primer paso", "Primeiro passo", "最初の一歩", "첫걸음");

        Reg(language, "ACH_DESC_FIRST_STEP",
            "İlk hayatta kalma koşuna başla.", "Enter your first survival run.", "Inizia la tua prima partita di sopravvivenza.", "Lancez votre première partie de survie.", "Starte deine erste Überlebensrunde.", "Ξεκίνα την πρώτη σου παρτίδα επιβίωσης.",
            "Начните свой первый забег на выживание.", "开始你的首场生存挑战。", "開始你的首場生存挑戰。", "Inicia tu primera partida de supervivencia.", "Comece sua primeira partida de sobrevivência.", "初めてのサバイバルに挑戦する。", "첫 생존 라운드를 시작하세요.");

        Reg(language, "ACH_TITLE_FIRST_VICTORY",
            "İlk Zafer", "First Victory", "Prima vittoria", "Première victoire", "Erster Sieg", "Πρώτη νίκη",
            "Первая победа", "首场胜利", "首場勝利", "Primera victoria", "Primeira vitória", "初勝利", "첫 승리");

        Reg(language, "ACH_DESC_FIRST_VICTORY",
            "İlk bossunu yen.", "Defeat your first boss.", "Sconfiggi il tuo primo boss.", "Battez votre premier boss.", "Besiege deinen ersten Boss.", "Νίκησε το πρώτο σου αφεντικό.",
            "Победите своего первого босса.", "击败你的第一个首领。", "擊敗你的第一個首領。", "Derrota a tu primer jefe.", "Derrote seu primeiro chefe.", "初めてボスを倒す。", "첫 보스를 처치하세요.");

        Reg(language, "ACH_TITLE_FIRST_MAP",
            "İlk Harita Açılışı", "Map Opened", "Mappa aperta", "Carte ouverte", "Karte geöffnet", "Ο χάρτης άνοιξε",
            "Карта открыта", "打开地图", "開啟地圖", "Mapa abierto", "Mapa aberto", "マップを開いた", "지도 열기");

        Reg(language, "ACH_DESC_FIRST_MAP",
            "Tam haritayı ilk kez aç.", "Open the full map for the first time.", "Apri la mappa completa per la prima volta.", "Ouvrez la carte complète pour la première fois.", "Öffne zum ersten Mal die vollständige Karte.", "Άνοιξε τον πλήρη χάρτη για πρώτη φορά.",
            "Впервые откройте полную карту.", "首次打开完整地图。", "首次開啟完整地圖。", "Abre el mapa completo por primera vez.", "Abra o mapa completo pela primeira vez.", "初めて全体マップを開く。", "전체 지도를 처음으로 여세요.");

        Reg(language, "ACH_TITLE_FIRST_EMOTE",
            "İlk İfade", "First Emote", "Prima emote", "Première émote", "Erstes Emote", "Πρώτη χειρονομία",
            "Первая эмоция", "首次表情", "首次表情", "Primer gesto", "Primeiro gesto", "初エモート", "첫 감정 표현");

        Reg(language, "ACH_DESC_FIRST_EMOTE",
            "İlk ifadeni kullan.", "Play your first emote.", "Usa la tua prima emote.", "Jouez votre première émote.", "Verwende dein erstes Emote.", "Χρησιμοποίησε την πρώτη σου χειρονομία.",
            "Используйте свою первую эмоцию.", "使用你的第一个表情。", "使用你的第一個表情。", "Usa tu primer gesto.", "Use seu primeiro gesto.", "初めてエモートを使う。", "첫 감정 표현을 사용하세요.");

        Reg(language, "ACH_TITLE_FIRST_UPGRADE",
            "İlk Geliştirme", "First Upgrade", "Primo potenziamento", "Première amélioration", "Erste Verbesserung", "Πρώτη αναβάθμιση",
            "Первое улучшение", "首次升级", "首次升級", "Primera mejora", "Primeira melhoria", "初アップグレード", "첫 업그레이드");

        Reg(language, "ACH_DESC_FIRST_UPGRADE",
            "Mağazadan veya karakter ustalığından bir geliştirme satın al.", "Buy a store or character mastery upgrade.", "Acquista un potenziamento in negozio o di maestria del personaggio.", "Achetez une amélioration en boutique ou de maîtrise du personnage.", "Kaufe eine Laden- oder Charaktermeisterschaftsverbesserung.", "Αγόρασε μια αναβάθμιση καταστήματος ή εξειδίκευσης χαρακτήρα.",
            "Купите улучшение в магазине или улучшение мастерства персонажа.", "购买一项商店升级或角色精通升级。", "購買一項商店升級或角色精通升級。", "Compra una mejora de la tienda o de maestría del personaje.", "Compre uma melhoria da loja ou de maestria do personagem.", "ショップまたはキャラクター熟練度のアップグレードを購入する。", "상점 또는 캐릭터 숙련도 업그레이드를 구매하세요.");

        Reg(language, "ACH_DESC_CLASS",
            "Şu sınıfla bir koşuya gir: {0}.", "Enter a run as this class: {0}.", "Inizia una partita con questa classe: {0}.", "Lancez une partie avec cette classe : {0}.", "Starte eine Runde mit dieser Klasse: {0}.", "Ξεκίνα μια παρτίδα με την κλάση {0}.",
            "Начните забег за класс «{0}».", "使用该职业进入一局：{0}。", "使用該職業進入一局：{0}。", "Inicia una partida con esta clase: {0}.", "Comece uma partida com esta classe: {0}.", "このクラスでプレイを開始する：{0}。", "이 클래스로 라운드를 시작하세요: {0}.");

        Reg(language, "ACH_NAME_PLASMA",
            "Plazma Elçisi", "Plasma Envoy", "Emissario del plasma", "Émissaire du plasma", "Plasmagesandter", "Απεσταλμένος του πλάσματος",
            "Посланник плазмы", "等离子使者", "電漿使者", "Enviado del plasma", "Emissário do plasma", "プラズマの使者", "플라스마 사절");

        Reg(language, "ACH_NAME_MAGMA",
            "Magma Elçisi", "Magma Envoy", "Emissario del magma", "Émissaire du magma", "Magmagesandter", "Απεσταλμένος του μάγματος",
            "Посланник магмы", "岩浆使者", "岩漿使者", "Enviado del magma", "Emissário do magma", "マグマの使者", "마그마 사절");

        Reg(language, "ACH_TITLE_TRIO",
            "Üç Farklı Sınıf", "Trio of Classes", "Trio di classi", "Trio de classes", "Klassentrio", "Τριάδα κλάσεων",
            "Три класса", "三种职业", "三種職業", "Trío de clases", "Trio de classes", "3つのクラス", "클래스 3종");

        Reg(language, "ACH_TITLE_FULL_ROSTER",
            "Tüm Kadro", "Full Roster", "Squadra al completo", "Effectif complet", "Alle Klassen", "Πλήρες ρόστερ",
            "Полный состав", "全职业阵容", "全職業陣容", "Plantilla completa", "Elenco completo", "全クラス制覇", "전 클래스");

        Reg(language, "ACH_TITLE_CLASSES",
            "{0} Farklı Sınıf", "{0} Different Classes", "{0} classi diverse", "{0} classes différentes", "{0} verschiedene Klassen", "{0} διαφορετικές κλάσεις",
            "Разные классы: {0}", "{0} 种不同职业", "{0} 種不同職業", "{0} clases distintas", "{0} classes diferentes", "{0}種類のクラス", "서로 다른 클래스 {0}종");

        Reg(language, "ACH_DESC_CLASSES",
            "{0} farklı sınıfla koşuya gir.", "Enter runs as {0} different classes.", "Inizia partite con {0} classi diverse.", "Lancez des parties avec {0} classes différentes.", "Starte Runden mit {0} verschiedenen Klassen.", "Ξεκίνα παρτίδες με {0} διαφορετικές κλάσεις.",
            "Начните забеги за {0} разных классов.", "使用 {0} 种不同职业进入对局。", "使用 {0} 種不同職業進入對局。", "Inicia partidas con {0} clases distintas.", "Comece partidas com {0} classes diferentes.", "{0}種類のクラスでプレイを開始する。", "서로 다른 클래스 {0}종으로 라운드를 시작하세요.");

        Reg(language, "ACH_TITLE_PLAYTIME",
            "{0} Dakika Oyun", "{0} Minutes Played", "{0} minuti di gioco", "{0} minutes de jeu", "{0} Minuten gespielt", "{0} λεπτά παιχνιδιού",
            "{0} минут игры", "游玩 {0} 分钟", "遊玩 {0} 分鐘", "{0} minutos de juego", "{0} minutos de jogo", "プレイ時間{0}分", "플레이 {0}분");

        Reg(language, "ACH_DESC_PLAYTIME",
            "Toplam {0} dakika aktif olarak oyna.", "Spend {0} minutes in active gameplay.", "Gioca attivamente per {0} minuti in totale.", "Jouez activement pendant {0} minutes au total.", "Spiele insgesamt {0} Minuten aktiv.", "Παίξε ενεργά για {0} λεπτά συνολικά.",
            "Проведите {0} минут в активной игре.", "累计进行 {0} 分钟的实际游玩。", "累計進行 {0} 分鐘的實際遊玩。", "Juega activamente durante {0} minutos en total.", "Jogue ativamente por {0} minutos no total.", "合計{0}分間プレイする。", "실제 플레이 시간 {0}분을 채우세요.");

        Reg(language, "ACH_TITLE_LUCK",
            "Şans Güldü", "Lucky Break", "Colpo di fortuna", "Coup de chance", "Glückstreffer", "Χτύπημα τύχης",
            "Удачный случай", "好运降临", "好運降臨", "Golpe de suerte", "Golpe de sorte", "幸運の一撃", "행운의 한 방");

        Reg(language, "ACH_DESC_LUCK",
            "Slot makinesinde destansı veya efsanevi bir sonuç elde et.", "Roll an Epic or Legendary result on the slot machine.", "Ottieni un risultato epico o leggendario alla slot machine.", "Obtenez un résultat épique ou légendaire à la machine à sous.", "Erziele ein episches oder legendäres Ergebnis am Automaten.", "Φέρε επικό ή θρυλικό αποτέλεσμα στον κουλοχέρη.",
            "Получите эпический или легендарный результат на игровом автомате.", "在老虎机上获得史诗或传说结果。", "在吃角子老虎上獲得史詩或傳說結果。", "Consigue un resultado épico o legendario en la tragamonedas.", "Obtenha um resultado épico ou lendário na caça-níqueis.", "スロットでエピックまたはレジェンダリーの結果を出す。", "슬롯머신에서 영웅 또는 전설 결과를 얻으세요.");

        Reg(language, "ACH_TITLE_WINS",
            "{0} Zafer", "{0} Victories", "{0} vittorie", "{0} victoires", "{0} Siege", "{0} νίκες",
            "Победы: {0}", "{0} 场胜利", "{0} 場勝利", "{0} victorias", "{0} vitórias", "{0}勝", "승리 {0}회");

        Reg(language, "ACH_DESC_WINS",
            "{0} boss yen.", "Defeat {0} bosses.", "Sconfiggi {0} boss.", "Battez {0} boss.", "Besiege {0} Bosse.", "Νίκησε {0} αφεντικά.",
            "Победите {0} боссов.", "击败 {0} 个首领。", "擊敗 {0} 個首領。", "Derrota a {0} jefes.", "Derrote {0} chefes.", "ボスを{0}体倒す。", "보스를 {0}마리 처치하세요.");

        Reg(language, "ACH_TITLE_ELIMINATIONS",
            "{0} Eleme", "{0} Eliminations", "{0} eliminazioni", "{0} éliminations", "{0} Eliminierungen", "{0} εξοντώσεις",
            "Устранения: {0}", "消灭 {0} 名敌人", "消滅 {0} 名敵人", "{0} eliminaciones", "{0} eliminações", "敵を{0}体撃破", "적 {0}마리 처치");

        Reg(language, "ACH_DESC_ELIMINATIONS",
            "{0} düşman ele.", "Eliminate {0} enemies.", "Elimina {0} nemici.", "Éliminez {0} ennemis.", "Eliminiere {0} Gegner.", "Εξόντωσε {0} εχθρούς.",
            "Устраните {0} врагов.", "消灭 {0} 名敌人。", "消滅 {0} 名敵人。", "Elimina a {0} enemigos.", "Elimine {0} inimigos.", "敵を{0}体倒す。", "적을 {0}마리 처치하세요.");

        Reg(language, "ACH_TITLE_DANCES",
            "Dans Çeşitliliği", "Dance Variety", "Varietà di balli", "Danses variées", "Tanzvielfalt", "Ποικιλία χορών",
            "Разные танцы", "多样舞步", "多樣舞步", "Variedad de bailes", "Variedade de danças", "多彩なダンス", "다양한 춤");

        Reg(language, "ACH_DESC_DANCES",
            "{0} farklı dans kullan.", "Play {0} different dances.", "Esegui {0} balli diversi.", "Faites {0} danses différentes.", "Führe {0} verschiedene Tänze auf.", "Εκτέλεσε {0} διαφορετικούς χορούς.",
            "Исполните {0} разных танцев.", "表演 {0} 种不同舞蹈。", "表演 {0} 種不同舞蹈。", "Realiza {0} bailes distintos.", "Execute {0} danças diferentes.", "{0}種類のダンスを踊る。", "서로 다른 춤 {0}종을 추세요.");

        Reg(language, "ACH_TITLE_FIRST_SPIN",
            "İlk Slot Çevirişi", "First Slot Spin", "Primo giro alla slot", "Premier tour de machine à sous", "Erster Automatendreh", "Πρώτη περιστροφή στον κουλοχέρη",
            "Первый спин", "首次拉动老虎机", "首次拉動吃角子老虎", "Primer giro de tragamonedas", "Primeira rodada na caça-níqueis", "初スロット", "첫 슬롯 회전");

        Reg(language, "ACH_DESC_FIRST_SPIN",
            "Slot makinesini ilk kez çevir.", "Spin the slot machine for the first time.", "Fai il tuo primo giro alla slot machine.", "Lancez votre premier tour de machine à sous.", "Drehe zum ersten Mal am Automaten.", "Παίξε στον κουλοχέρη για πρώτη φορά.",
            "Впервые запустите игровой автомат.", "首次转动老虎机。", "首次轉動吃角子老虎。", "Gira la tragamonedas por primera vez.", "Gire a caça-níqueis pela primeira vez.", "初めてスロットを回す。", "슬롯머신을 처음으로 돌리세요.");

        Reg(language, "ACH_TITLE_SPINS",
            "{0} Slot Çevirişi", "{0} Slot Spins", "{0} giri alla slot", "{0} tours de machine à sous", "{0} Automatendrehs", "{0} περιστροφές στον κουλοχέρη",
            "Спины: {0}", "转动老虎机 {0} 次", "轉動吃角子老虎 {0} 次", "{0} giros de tragamonedas", "{0} rodadas na caça-níqueis", "スロット{0}回", "슬롯 회전 {0}회");

        Reg(language, "ACH_DESC_SPINS",
            "Slot makinesini {0} kez çevir.", "Spin the slot machine {0} times.", "Fai {0} giri alla slot machine.", "Lancez {0} tours de machine à sous.", "Drehe {0}-mal am Automaten.", "Παίξε {0} φορές στον κουλοχέρη.",
            "Запустите игровой автомат {0} раз.", "转动老虎机 {0} 次。", "轉動吃角子老虎 {0} 次。", "Gira la tragamonedas {0} veces.", "Gire a caça-níqueis {0} vezes.", "スロットを{0}回回す。", "슬롯머신을 {0}번 돌리세요.");

        Reg(language, "ACH_TITLE_LEGENDARIES",
            "{0} Efsanevi Sonuç", "{0} Legendary Hits", "{0} risultati leggendari", "{0} résultats légendaires", "{0} legendäre Treffer", "{0} θρυλικά αποτελέσματα",
            "Легендарные результаты: {0}", "{0} 次传说结果", "{0} 次傳說結果", "{0} resultados legendarios", "{0} resultados lendários", "レジェンダリー{0}回", "전설 결과 {0}회");

        Reg(language, "ACH_DESC_LEGENDARIES",
            "Slot makinesinde {0} efsanevi sonuç elde et.", "Roll {0} Legendary results on the slot machine.", "Ottieni {0} risultati leggendari alla slot machine.", "Obtenez {0} résultats légendaires à la machine à sous.", "Erziele {0} legendäre Ergebnisse am Automaten.", "Φέρε {0} θρυλικά αποτελέσματα στον κουλοχέρη.",
            "Получите {0} легендарных результатов на игровом автомате.", "在老虎机上获得 {0} 次传说结果。", "在吃角子老虎上獲得 {0} 次傳說結果。", "Consigue {0} resultados legendarios en la tragamonedas.", "Obtenha {0} resultados lendários na caça-níqueis.", "スロットでレジェンダリーの結果を{0}回出す。", "슬롯머신에서 전설 결과를 {0}회 얻으세요.");

        Reg(language, "ACH_TITLE_UPGRADES",
            "{0} Geliştirme", "{0} Upgrades Purchased", "{0} potenziamenti acquistati", "{0} améliorations achetées", "{0} Verbesserungen gekauft", "{0} αγορασμένες αναβαθμίσεις",
            "Купленные улучшения: {0}", "购买 {0} 项升级", "購買 {0} 項升級", "{0} mejoras compradas", "{0} melhorias compradas", "アップグレード{0}回購入", "업그레이드 {0}회 구매");

        Reg(language, "ACH_DESC_UPGRADES",
            "Mağazadan veya karakter ustalığından toplam {0} geliştirme satın al.", "Buy {0} store or character mastery upgrades.", "Acquista {0} potenziamenti in negozio o di maestria del personaggio.", "Achetez {0} améliorations en boutique ou de maîtrise du personnage.", "Kaufe {0} Laden- oder Charaktermeisterschaftsverbesserungen.", "Αγόρασε {0} αναβαθμίσεις καταστήματος ή εξειδίκευσης χαρακτήρα.",
            "Купите {0} улучшений в магазине или улучшений мастерства персонажа.", "购买共 {0} 项商店升级或角色精通升级。", "購買共 {0} 項商店升級或角色精通升級。", "Compra {0} mejoras de la tienda o de maestría del personaje.", "Compre {0} melhorias da loja ou de maestria do personagem.", "ショップまたはキャラクター熟練度のアップグレードを{0}回購入する。", "상점 또는 캐릭터 숙련도 업그레이드를 {0}번 구매하세요.");

        Reg(language, "ACH_TITLE_SURVIVAL",
            "{0} Dakika Hayatta Kal", "Survive {0} Minutes", "Sopravvivi {0} minuti", "Survivre {0} minutes", "{0} Minuten überleben", "Επιβίωση {0} λεπτών",
            "Выжить {0} минут", "生存 {0} 分钟", "生存 {0} 分鐘", "Sobrevive {0} minutos", "Sobreviva {0} minutos", "{0}分間生き延びる", "{0}분 생존");

        Reg(language, "ACH_DESC_SURVIVAL",
            "Tek koşuda {0} dakika hayatta kal.", "Survive {0} minutes in a single run.", "Sopravvivi {0} minuti in una sola partita.", "Survivez {0} minutes au cours d’une même partie.", "Überlebe {0} Minuten in einer einzigen Runde.", "Επίβιωσε για {0} λεπτά σε μία παρτίδα.",
            "Продержитесь {0} минут в одном забеге.", "在单局中生存 {0} 分钟。", "在單局中生存 {0} 分鐘。", "Sobrevive {0} minutos en una sola partida.", "Sobreviva {0} minutos em uma única partida.", "1回のプレイで{0}分間生き延びる。", "한 라운드에서 {0}분 동안 생존하세요.");

        Reg(language, "ACH_TITLE_MAPS",
            "Haritayı {0} Kez Aç", "{0} Map Openings", "{0} aperture della mappa", "{0} ouvertures de carte", "Karte {0}-mal öffnen", "{0} ανοίγματα χάρτη",
            "Открытия карты: {0}", "打开地图 {0} 次", "開啟地圖 {0} 次", "{0} aperturas del mapa", "Mapa aberto {0} vezes", "マップを{0}回開く", "지도 열기 {0}회");

        Reg(language, "ACH_DESC_MAPS",
            "Tam haritayı {0} kez aç.", "Open the full map {0} times.", "Apri la mappa completa {0} volte.", "Ouvrez la carte complète {0} fois.", "Öffne die vollständige Karte {0}-mal.", "Άνοιξε τον πλήρη χάρτη {0} φορές.",
            "Откройте полную карту {0} раз.", "打开完整地图 {0} 次。", "開啟完整地圖 {0} 次。", "Abre el mapa completo {0} veces.", "Abra o mapa completo {0} vezes.", "全体マップを{0}回開く。", "전체 지도를 {0}번 여세요.");

        Reg(language, "ACH_TITLE_EMOTES",
            "{0} İfade Kullan", "{0} Emotes Played", "{0} emote usate", "{0} émotes jouées", "{0} Emotes verwendet", "{0} χειρονομίες",
            "Использовано эмоций: {0}", "使用表情 {0} 次", "使用表情 {0} 次", "{0} gestos usados", "{0} gestos usados", "エモート{0}回", "감정 표현 {0}회");

        Reg(language, "ACH_DESC_EMOTES",
            "Toplam {0} ifade kullan.", "Play emotes {0} times.", "Usa le emote {0} volte.", "Jouez des émotes {0} fois.", "Verwende {0}-mal ein Emote.", "Χρησιμοποίησε χειρονομίες {0} φορές.",
            "Используйте эмоции {0} раз.", "使用表情共 {0} 次。", "使用表情共 {0} 次。", "Usa gestos {0} veces.", "Use gestos {0} vezes.", "エモートを{0}回使う。", "감정 표현을 {0}번 사용하세요.");

        Reg(language, "ACH_TITLE_ALL_DANCES",
            "Tüm Danslar", "All the Dances", "Tutti i balli", "Toutes les danses", "Alle Tänze", "Όλοι οι χοροί",
            "Все танцы", "全部舞蹈", "全部舞蹈", "Todos los bailes", "Todas as danças", "全ダンス制覇", "모든 춤");

        Reg(language, "ACH_DESC_ALL_DANCES",
            "İfade çarkındaki {0} dansın her birini kullan.", "Play all {0} dances on the emote wheel.", "Esegui tutti i {0} balli della ruota delle emote.", "Faites les {0} danses de la roue des émotes.", "Führe alle {0} Tänze im Emote-Rad auf.", "Εκτέλεσε και τους {0} χορούς του τροχού χειρονομιών.",
            "Исполните все танцы из колеса эмоций ({0}).", "表演表情轮盘上的全部 {0} 种舞蹈。", "表演表情轉盤上的全部 {0} 種舞蹈。", "Realiza los {0} bailes de la rueda de gestos.", "Execute todas as {0} danças da roda de gestos.", "エモートホイールの全{0}種類のダンスを踊る。", "감정 표현 휠의 춤 {0}종을 모두 추세요.");

        Reg(language, "ACH_TITLE_MASTERY",
            "Ustalık Seviyesi {0}", "Mastery Rank {0}", "Grado maestria {0}", "Rang de maîtrise {0}", "Meisterschaftsrang {0}", "Βαθμίδα εξειδίκευσης {0}",
            "Ранг мастерства {0}", "精通等级 {0}", "精通等級 {0}", "Rango de maestría {0}", "Grau de maestria {0}", "熟練度ランク{0}", "숙련도 등급 {0}");

        Reg(language, "ACH_DESC_MASTERY",
            "Bir karakteri ustalık seviyesi {0} düzeyine çıkar.", "Reach mastery rank {0} with any character.", "Raggiungi il grado maestria {0} con un personaggio.", "Atteignez le rang de maîtrise {0} avec un personnage.", "Erreiche mit einem beliebigen Charakter Meisterschaftsrang {0}.", "Φτάσε στη βαθμίδα εξειδίκευσης {0} με έναν χαρακτήρα.",
            "Достигните ранга мастерства {0} любым персонажем.", "让任意角色达到精通等级 {0}。", "讓任意角色達到精通等級 {0}。", "Alcanza el rango de maestría {0} con cualquier personaje.", "Alcance o grau de maestria {0} com qualquer personagem.", "いずれかのキャラクターで熟練度ランク{0}に達する。", "아무 캐릭터로나 숙련도 등급 {0}에 도달하세요.");
    }
}
