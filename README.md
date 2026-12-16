# Ultimate Football

**Unity 6 da yaratilgan, protsedural 3D stadion va to‘liq 11v11 match tizimiga ega futbol o‘yini.**

Ultimate Football — bitta bootstrap sahnasidan ishga tushadigan, real vaqtda 11v11 simulyatsiya qiluvchi mobil futbol loyihasi. O‘yinchi AI, to‘p fizikasi, pozitsion bosim, almashtirishlar, ofsayd, penalti va penaltilar seriyasi kabi qoidalar bitta yaxlit match engine ichida jamlangan. Stadion, maydon, tomoshabinlar, forma va o‘yinchilar hammasi runtime da yaratiladi, shuning uchun loyihada og‘ir prefab va asset bog‘liqliklari yo‘q.

---

## Loyiha haqida

- **Nomi:** Ultimate Football
- **Janr:** 3D futbol simulyatsiyasi / arcade
- **Platforma:** Unity Editor, Android (APK)
- **Unity versiyasi:** `6000.0.61f1`
- **Render pipeline:** Universal Render Pipeline (URP) `17.0.3`
- **Til:** C# 9
- **Mobil target:** ARMv7 (32-bit), IL2CPP, Android 8.0 (API 26)+

O‘yin beshta rejimni o‘z ichiga oladi:

1. **Quick Match** — ikkita klubni tanlab, darhol o‘yin o‘ynash.
2. **1 VS AI** — internet va server talab qilmasdan, bitta outfield futbolchi va bitta darvozabon bilan o‘ynaladigan offline Player vs AI rejimi.
3. **Career** — to‘liq davra tizimli liga mavsumi, turnir jadvali va chempionlik.
4. **Tournament** — 8 klublik nokaut turniri: chorak final, yarim final va final.
5. **Online** — real TCP transport, room lobby, player ready va host-start bilan ishlaydigan server-authoritative multiplayer. Server manzili sozlanadi; ulanish bo‘lmasa **SERVER OFFLINE** ko‘rsatiladi va soxta status yaratilmaydi.

---

## Asosiy imkoniyatlar

### 11v11 match tizimi
- Har bir jamoa uchun 11 nafar asosiy o‘yinchi va 7 nafar zaxira o‘yinchisi.
- 4-3-3, 4-4-2, 4-2-3-1, 3-5-2 va 4-1-4-1 tuzilmalari.
- To‘liq 90 daqiqalik match, qo‘shilgan vaqt, tanaffus va ikkinchi bo‘lim.
- Gol, burchak to‘pi, darvoza to‘pi, aut, erkin zarba va penalti qoidalarini qayta ishlash.
- Ofsayd, sariq/qizil kartochka, xato va penaltilar seriyasi.
- Uchta almashtirish; AI charchagan o‘yinchilarni avtomatik almashtiradi, foydalanuvchi `V` tugmasi bilan almashtirish so‘rov yuboradi.

### Offline 1 VS AI (1v1)
- Har bir jamoa uchun bitta hujumkor outfield futbolchi va bitta AI darvozabon maydonga tushadi; 11v11 Quick Match saqlanib qoladi.
- Mavjud `MatchEngine`, `PlayerBrain`, `TeamBrain` va `GoalkeeperBrain` orqali AI to‘pni olib yuradi, hujum qiladi, pas tanlaydi, zarba beradi, to‘pni olib tashlashga harakat qiladi va darvozani himoya qiladi.
- 1v1 himoyada AI oldindan goal-side pozitsiya egallaydi, harakatlanayotgan o‘yinchining tezligini hisoblab kesish nuqtasiga o‘tadi. Hujumda zarba burchagini tekshiradi, darvozabondan uzoqroq tomonga nishan oladi va dribling targetini maydon ichida ushlaydi.
- Darvozabon har yangi possessionda distribution taymerini qayta boshlaydi; zarba, tackle va gol uchun haqiqiy `PlayerAnimator` actionlari ishga tushiriladi.
- **Easy / Medium / Hard** qiyinchiliklari AI reaksiyasi, aniqligi va harakat tezligini o‘zgartiradi. Hard AI ham foydalanuvchi futbolchisidan tezroq bo‘lmaydi.
- O‘yin to‘liq offline ishlaydi: match vaqti, gol, kick-off, pauza, full-time, `R` bilan rematch va `ESC` bilan menyuga qaytish mavjud. HUD’dagi **PAUSE / RESUME / REMATCH / MENU** tugmalari bu amallarni klaviaturasiz, mobil ekranda bajaradi.
- Full-time paneli foydalanuvchi natijasiga ko‘ra **VICTORY / DEFEAT / DRAW** ko‘rsatadi, zarbalar, aniq zarbalar, possession va paslarni ikki jamoa uchun jamlaydi. 1v1 natijada tanlangan Easy/Medium/Hard qiyinchiligi ham ko‘rinadi.
- Virtual joystick, sprint, pass, shoot, tackle va player switching ishlaydi. `SWITCH` 1v1 da outfield futbolchi va darvozabonni tanlash imkonini beradi; bench bo‘lmagani uchun `SUB` tugmasi yashiriladi.

### O‘yinchi AI
- Jamoa darajasidagi `TeamBrain`: pozitsion shakl, bosimchi va ikkinchi bosimchi tayinlash, himoya chizig‘i.
- Individual `PlayerBrain`: to‘p bilan harakat, pas tanlash, keng qanotdan kross, zarba, himoya, erkin to‘pni olish, hujumkor yugurish.
- Darvozabon AI: burchakni toraytirish, penalti maydonchaga chiqish, sho‘ng‘ish, to‘pni qaytarish va darvozadan uzatish.
- Qiyinchilik darajasiga qarab AI reaksiya tezligi, pas/ Zarba aniqligi va bosim intensivligi o‘zgaradi.

### To‘p fizikasi
- `Rigidbody` asosidagi haqiqiy to‘qnashuvlar.
- Kvadratik havo qarshiligi, Magnus effekti (to‘p aylanishi), rolling friction.
- To‘pning egallanishi, dribling, pas, zarba va darvozabon ushlashi.
- Har bir o‘yinchining tanasi `CapsuleCollider` va kinematik `Rigidbody` bilan ta’minlangan: tez pas va zarbalar himoyachilardan sakraydi, `lastTouch` attributsiyasi yangilanadi. Pas/zarbadan keyin o‘z kollayderi qisqa muddat e’tiborsiz qoldiriladi, shuning uchun orqaga uzatilgan pas o‘yinchi tanasiga tegib qolmaydi.
- Maydon chetlarida avtomatik qayta boshlash (aut, burchak, darvoza to‘pi).

### 3D va vizual
- Runtime da quriladigan to‘liq 3D stadion: tribunalar, tom, yoritish, reklama taxtalari, bayroqlar.
- Protssedural maydon, chiziqlar, darvoza to‘ri va darvozalar.
- 14 suyakdan iborat protsedural o‘yinchi rig‘i: yugurish, pas, zarba, sho‘ng‘ish, nishonlash animatsiyalari.
- Tomoshabinlar instanced render orqali chiziladi.
- URP uchun maxsus crowd va sky shaderlari.

### Professional audio
- Stadion crowd ambience, gol paytidagi cheer, hakam hushtagi, to‘p tepish/pas, darvozaga zarba, darvoza ustuni va to‘r ovozlari.
- O‘yin boshlanishi va tugashi hushtagi, menu musiqasi va match eventlariga avtomatik audio reaksiyasi.
- `AudioDirector` musiqani, SFXni va crowd ovozlarini alohida `AudioSource` orqali boshqaradi.
- Settingsda **Master**, **Music** va **SFX** volumelari alohida sozlanadi.
- Barcha ovozlar runtime’da protsedural yaratiladi; tashqi audio asset talab qilinmaydi.

### Multiplayer va network arxitekturasi
- `INetworkTransport` abstraksiyasi: WebSocket, UDP yoki relay transportini o‘yin kodini o‘zgartirmasdan ulash mumkin.
- `NetworkMatchServer` server-authoritative simulation, snapshot yaratish va client input’ni qayta ishlashni bajaradi.
- `NetworkMatchClient` input yuboradi, snapshot qabul qiladi va kechikishga chidamli interpolation ko‘rsatadi.
- `NetworkLobbyServer` va `NetworkLobbyClient` room yaratish, room’ga qo‘shilish, xatolik javoblari va authoritative `RoomInfo` holatini transportdan mustaqil boshqaradi.
- `TcpNetworkTransport` real TCP server/client, length-prefixed framing, client ID tayinlash, ping/pong, disconnect va qayta ulanishni bajaradi.
- `OnlineMatchCoordinator` host/server va client oqimlarini birlashtiradi: lobby, ready, start, snapshot apply va input yuborish.
- `Server/UltimateFootballServer` — .NET 8 lobby/relay server; Unity host `NetworkMatchServer` orqali authoritative simulationni ishga tushiradi.
- Binary input/snapshot serializer, 20 Hz snapshot rate, room matchmaking, reconnect backoff va 2v2 uchun ko‘p player/client bog‘lash tayyor.
- Offline Quick Match, 1 VS AI, Career va Tournament rejimlari network kodidan butunlay mustaqil ishlaydi.
- `OfflineNetworkTransport` har doim Offline qoladi va soxta online ulanish yaratmaydi; real transport `NetworkTransportFactory.Register` orqali ulanadi.
- Online lobby UI: server manzil, room code, create/join, o‘yinchilar ro‘yxati, ready, host start va leave.

### UI va o‘yin oqimi
- Runtime uGUI: asosiy menyu, Play menyusi, klub tanlash, Settings, Squad Management, Career hub, turnir bracketi, match HUD, xabarlar, pauza, yakuniy natija.
- Match HUD: hisob tablosi, o‘yin vaqti, bosqich indikatori, stamina paneli, possession/attack indikatorlari, radar, real-time statistika va to‘liq touch boshqaruv tugmalari. `Screen.safeArea` asosida butun HUD notch va navigatsiya zonalaridan saqlanadi; ekran o‘zgarganda yangilanadi.
- Touch boshqaruv: PASS, SHOT, THROUGH, SPRINT, TACKLE, SWITCH, SKILL va SUB tugmalari, shuningdek multitouch virtual joystick. Joystick bitta barmoqni kuzatadi, ikkinchi barmoq tugmalarni bosadi.
- Match kamera: to‘pni kuzatuvchi dinamik broadcast kamera, gol zarbasi uchun pastky-goal effect va `BeginReplay` / `EndReplay` replay kamera tizimi.
- 1v1 mobil kamera: to‘p va boshqarilayotgan futbolchi o‘rtasida silliq fokus, yaqinroq touchline pozitsiya va masofaga qarab 34°–42° avtomatik FOV. Futbolchi to‘pdan uzoqlashsa kengayadi, yaqinlashsa yana yaqinlashadi.
- Settings: qiyinchilik, match davomiyligi, radar, kunduzi/tungi match, avtomatik almashtirish, avtomatik o‘yinchi tanlash, kamera balandligi, Low/Medium/High grafika sifati va alohida Master/Music/SFX volumelari.
- Grafika sifati: Low — 30 FPS, o‘chirilgan anti-aliasing va qisqa soyalar; Medium/High — 60 FPS, yuqori anti-aliasing va uzoq soya masofasi.
- Squad Management: 11 nafar asosiy va 7 nafar zaxira o‘yinchisi, tuzilma almashtirish va reyting ko‘rsatkichlari.
- Klub reytingi, tuzilma, qiyinchilik darajasi va formalar.
- Career jadvali, turnir bracketi va match natijalarini saqlash.

---

## Texnologiyalar

| Qatlam | Texnologiya |
|---|---|
| Engine | Unity `6000.0.61f1` |
| Render | Universal Render Pipeline `17.0.3` |
| UI | Unity uGUI `2.0.0` |
| Til | C# 9 |
| Fizika | Unity Rigidbody / Collider / PhysicsMaterial |
| Audio | `UnityEngine.AudioSource` + protsedural `AudioClip` |
| Network | Custom `INetworkTransport`, binary serializer, server-authoritative snapshots |
| Test | Unity Test Framework `1.4.5` + headless .NET check |
| Mobil build | Android IL2CPP, ARMv7 (32-bit) |
| Yordamchi tooling | .NET 8 SDK, NUnit, Bash, Batch |

---

## Papkalar tuzilishi

```text
UltimateFootball/
├── Assets/
│   ├── _Project/
│   │   ├── Editor/
│   │   │   ├── BuildCommands.cs        # Android APK build entry point
│   │   │   └── ProjectSetup.cs         # URP pipeline initialization
│   │   ├── Resources/
│   │   │   └── Shaders/
│   │   │       ├── Crowd.shader        # Instanced crowd shader
│   │   │       └── Sky.shader          # Stadium sky shader
│   │   ├── Scenes/
│   │   │   └── Main.unity              # Single bootstrap scene
│   │   └── Scripts/
│   │       ├── AI/                     # TeamBrain, PlayerBrain, GoalkeeperBrain
│   │       ├── Audio/                  # Procedural audio factory, AudioDirector, stadium tags
│   │       ├── Core/                   # Constants, save system, service registry
│   │       ├── Data/                   # Clubs, squads, formations, career, tournament
│   │       ├── Match/                  # MatchEngine, clock, restarts, substitutions
│   │       ├── Network/                # Transport, serializer, matchmaking, reconnect, server/client
│   │       ├── Presentation/           # Bootstrap, HUD, camera, input, stadium
│   │       ├── Rendering/              # Runtime material library
│   │       ├── Simulation/             # Ball, PlayerAgent, PlayerRig, PlayerAnimator
│   │       └── UF.Gameplay.asmdef      # Runtime assembly definition
│   └── Tests/
│       ├── EditMode/
│       │   ├── AudioConstructionTests.cs
│       │   ├── FrontEndConstructionTests.cs
│       │   ├── GameplayDataTests.cs
│       │   ├── MatchHudConstructionTests.cs
│       │   ├── MatchPresentationConstructionTests.cs
│       │   ├── NetworkConstructionTests.cs
│       │   └── UF.EditModeTests.asmdef
│       └── PlayMode/
│           ├── MatchPlayModeTests.cs
│           └── UF.PlayModeTests.asmdef
├── Packages/
│   └── manifest.json
├── ProjectSettings/
│   ├── ProjectSettings.asset
│   ├── ProjectVersion.txt
│   └── EditorBuildSettings.asset
├── Tools/
│   ├── UnityApiStubs/                  # Compile-time UnityEngine stubs
│   ├── TestApiStubs/                   # Compile-time NUnit/TestRunner stubs
│   ├── UnityCompilationCheck/           # Semantic compilation check
│   ├── TestCompilationCheck/            # EditMode/PlayMode test-source compilation
│   ├── GameplayCheck/                   # Headless 11v11 gameplay smoke test
│   ├── HeadlessEditModeRunner/          # Executes EditMode tests with the API stubs
│   ├── check-android-build.sh           # Android ARMv7/IL2CPP config check
│   └── run-unity-compilation-check.sh
├── run.sh                              # macOS / Linux helper
├── run.bat                             # Windows helper
├── .gitignore
├── .gitattributes
└── README.md
```

---

## Talablar

### Unity
- Unity `6000.0.61f1` (Unity 6).
- Unity Hub orqali o‘rnatilgan modullar:
  - **Android Build Support**
  - **OpenJDK**
  - **Android SDK & NDK Tools**

### Yordamchi tekshiruvlar uchun
- .NET 8 SDK (`dotnet`).
- Unity o‘rnatilmagan muhitda ham `run.sh check` ishlaydi: u semantic kompilyatsiya, headless gameplay testini, test manbalari kompilyatsiyasini va headless EditMode testlarini ishga tushiradi.
- `./run.sh android-env` Unity Editor, JDK (`javac`), Android SDK/NDK va Unity Android Build Support holatini tekshiradi.

### Android
- Android 8.0 (API 26) yoki yangi qurilma.
- USB debugging yoqilgan bo‘lishi kerak.
- `adb` (Android Platform Tools) ixtiyoriy, lekin APK o‘rnatish uchun qulay.

---

## Unity’dan ochish

1. **Unity Hub** ni oching.
2. **Add** → **Add project from disk** ni tanlang.
3. Loyiha papkasini tanlang: `.../UltimateFootball`.
4. Unity versiyasi `6000.0.61f1` ekanligini tekshiring.
5. **Open project** bosing.
6. Birinchi ochishda Unity paketlarni import qiladi. Bu bir necha daqiqa olishi mumkin.
7. Loyiha ochilgach, `Assets/_Project/Scenes/Main.unity` sahnasini oching.
8. **Play** tugmasini bosing.

> **ESLATMA:** `ProjectSetup.cs` birinchi editor sessiyasida URP pipeline assetlarini avtomatik yaratadi va `GraphicsSettings` ga ulaydi. Agar Unity sahnani to‘q binafsha (magenta) rangda ko‘rsatsa, `UF → Setup Project` menyusini bir marta bosing.

---

## Ishga tushirish

### 1. Unity Editor orqali
- `Main.unity` sahnasini oching.
- `Play` tugmasini bosing.
- Asosiy menyudan **PLAY → Quick Match / 1 VS AI / Career / Tournament / Online** ni tanlang. **1 VS AI** klub tanlashda `Q/E` bilan Easy, Medium yoki Hard ni tanlaydi. **SQUAD** ekranida tuzilma va tarkibni, **SETTINGS** ekranida qiyinchilik, match davomiyligi, radar, kunduzi/tungi match, kamera va audio sozlamalarini o‘zgartirishingiz mumkin.
- **Online** hozircha server integratsiyasi uchun tayyor: transport ro‘yxatdan o‘tmaguncha **SERVER OFFLINE** ko‘rsatadi va offline rejimlarni buzmaydi.

### 2. macOS / Linux

```bash
# Default: semantic compilation + gameplay + headless EditMode tests
./run.sh

# Faqat gameplay smoke test
./run.sh gameplay

# Headless testlar + Unity o‘rnatilgan bo‘lsa, Unity EditMode/PlayMode testlari
./run.sh test

# Unity batch mode da kompilyatsiya
./run.sh unity-check

# Real TCP lobby/relay serverni ishga tushirish (default 7777)
./run.sh server

# Android ARMv7/IL2CPP build konfiguratsiyasini tekshirish
./run.sh build-check

# Unity va Android SDK/NDK/JDK tayyorligini tekshirish
./run.sh android-env

# Android APK yaratish
./run.sh build-apk

# Loyihani Unity Editor da ochish
./run.sh open

# Build artefaktlarini tozalash
./run.sh clean

# Hammasi: check + unity-check + test + build-check + build-apk
./run.sh all
```

### 3. Windows

```bat
run.bat
run.bat gameplay
run.bat test
run.bat build-apk
run.bat open
run.bat clean
run.bat all
```

`run.bat` Unity Editor avtomatik qidiradi. Agar Unity boshqa joyda bo‘lsa, `UNITY_EDITOR` o‘zgaruvchisini Unity `Unity.exe` yo‘liga yo‘naltiring.

---

## Boshqaruv

| Tugma | Harakat |
|---|---|
| `WASD` / strelkalar | Harakat |
| `Shift` | Sprint |
| `Space` (qisqa) | Pas |
| `Space` (ushlab turish) | Zarba kuchini to‘ldirish |
| `E` | To‘pni bo‘shliqqa uzatish (through ball) |
| `J` / `LeftCtrl` | To‘p tortib olish |
| `L` | Skill move |
| `C` | Boshqa o‘yinchiga o‘tish |
| `V` | Almashtirish so‘rovi |
| `H` | Boshqaruv yordamini yashirish/ko‘rsatish |
| `Esc` / `P` | Pauza |

Touch HUD’da `PASS`, `SHOT`, `THROUGH`, `SPRINT`, `TACKLE`, `SWITCH`, `SKILL` va `SUB` tugmalari, shuningdek harakat uchun multitouch virtual joystick mavjud. Joystick faqat o‘z barmog‘ini kuzatadi, shuning uchun bir vaqtda harakat va tugma bosish mumkin.

Penalti paytida strelkalar bilan yo‘nalish tanlanadi, `Space` yoki `Enter` bilan zarba beriladi.

---

## Android APK build qilish

### 1. Unity Hub orqali
1. **Unity Hub → Installs → Unity 6000.0.61f1 → Add modules**.
2. **Android Build Support**, **OpenJDK** va **Android SDK & NDK Tools** ni o‘rnating.
3. Loyihani oching.
4. **File → Build Settings** oching.
5. **Android** platformasini tanlang va **Switch Platform** bosing.
6. **Build** bosing va `Builds/Android/UltimateFootball.apk` faylini saqlang.

### 2. Terminal orqali

```bash
./run.sh build-apk
```

yoki to‘g‘ridan-to‘g‘ri Unity:

```bash
Unity -batchmode -nographics \
  -projectPath "$(pwd)" \
  -executeMethod UF.Editor.BuildCommands.BuildAndroid \
  -quit \
  -logFile Logs/AndroidBuild.log
```

Natija:

```text
Builds/Android/UltimateFootball.apk
```

### 3. GitHub Actions orqali (APK fayli shu yerda yaratiladi)

`.github/workflows/android-apk.yml` repozitoriydagi `Assets/`, `Packages/` va `ProjectSettings/` fayllaridan Unity yordamida APK yaratadi:

- `config-check` — `./run.sh check` va `./run.sh build-check` tekshiruvlari.
- `build-apk` — Unity `6000.0.61f1`, Android ARMv7 + IL2CPP, `UF.Editor.BuildCommands.BuildAndroid` orqali `Builds/Android/UltimateFootball.apk` hosil qiladi.
- APK mavjudligi, ZIP butunligi va `lib/armeabi-v7a/libil2cpp.so` tekshiriladi; o‘lcham va SHA-256 run summary’da ko‘rsatiladi.
- `UltimateFootball.apk` **UltimateFootball-Android-APK** artifact sifatida yuklanadi (30 kun saqlanadi).
- `v*` tag yoki `publish_release` belgilansa, APK GitHub Release’ga ham biriktiriladi.

> Unity litsenziyasisiz hech qanday CI haqiqiy Unity APK yarata olmaydi — bu kod bilan emas, Unity hisobi bilan bog‘liq. Unity Personal uchun qo‘lda `.alf/.ulf` aktivatsiya olib tashlangan; CI Unity ID email + paroli bilan vaqtinchalik Personal seat oladi va build oxirida qaytaradi (yoki `UNITY_SERIAL` / `UNITY_LICENSE` ishlatiladi). Kompyuter va Unity Hub shart emas.

**Bir marta sozlash:**

1. `https://id.unity.com` da Unity ID yarating yoki hisobga kiring. **Parolli login** bo‘lishi shart — Google / Apple / Facebook orqali kirishda parol bo‘lmaydi va CI kira olmaydi.
2. `https://id.unity.com` → **Security** → **Two-factor authentication** ni o‘chiring. Headless CI 2FA kodini kiritolmaydi.
3. Unity yuborgan **new device / verify your email** xatini tasdiqlang (hosted runner IP manzili har run’da o‘zgaradi).
4. GitHub → repo → **Settings → Secrets and variables → Actions → New repository secret**:
   - `UNITY_EMAIL` — Unity ID email manzili
   - `UNITY_PASSWORD` — Unity ID paroli
5. Ixtiyoriy: `UNITY_SERIAL` (Plus/Pro serial), `UNITY_LICENSE` (`.ulf` fayli mazmuni), `ANDROID_KEYSTORE_NAME`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS` (release imzolash). Ularsiz APK Unity debug keystore bilan imzolanadi va o‘rnatish mumkin bo‘ladi.

**APK olish:**

```bash
gh auth login
gh secret set UNITY_EMAIL
gh secret set UNITY_PASSWORD
gh workflow run android-apk.yml
gh run watch
gh run download --name UltimateFootball-Android-APK
```

Yoki brauzerda: **Actions → Android APK → Run workflow → Run workflow**. Build taxminan 10–25 daqiqa davom etadi. Tugagach, run sahifasidagi **Artifacts → UltimateFootball-Android-APK** arxivini yuklab oling — ichida `UltimateFootball.apk` bo‘ladi.

**Qo‘shimcha:**

- Tag bilan Release: `git tag v1.0.0 && git push origin v1.0.0`. Qo‘lda ishga tushirishda **publish_release** katagini belgilash ham `apk-<run number>` Release’ini yaratadi.
- Har push’da avtomatik build kerak bo‘lsa, repo **Variables** bo‘limiga `APK_ON_PUSH=true` qo‘shing. Aks holda workflow faqat qo‘lda va `v*` tag’larida ishlaydi (har push’da litsenziya xatosi chiqmasligi uchun).
- `version_code` maydoni APK’ning `versionCode` qiymatini belgilaydi.

**Ko‘p uchraydigan xato:** `Unity rejected the account credentials, or wants a second factor`, log’da esa `Failed getting authentication token. Unauthorized: {"message": "Invalid Credential", "code": "143.002"}` (HTTP 401). Bu Unity ID paroli noto‘g‘ri, 2FA yoqilgan, Google/Apple social login ishlatilgan, yangi qurilma tasdiqlanmagan yoki secret qiymatiga ortiqcha bo‘shliq / yangi satir qo‘shilib qolgan degani. Tekshirish tartibi:

1. Brauzerda (inkognito oynada) `https://id.unity.com` ga aynan shu email va parol bilan kiring. Kirilmasa — parol xato yoki hisob social login.
2. **Security → Two-factor authentication** o‘chiq ekanini va email tasdiqlanganini tekshiring.
3. Secret’larni qayta yozing. `gh` bilan yozayotganda oxiriga `\n` qo‘shilib qolmasligi uchun:
   ```bash
   printf '%s' 'PAROL' | gh secret set UNITY_PASSWORD
   printf '%s' 'email@example.com' | gh secret set UNITY_EMAIL
   ```
4. Workflow’ni qayta ishga tushiring. Run summary’da aniq ko‘rsatma va secret uzunliklari chiqadi.

Bu xatolik loyiha kodi yoki GitHub ruxsatlari bilan tuzatilmaydi — faqat Unity hisobi / secret’lar to‘g‘rilanishi kerak.

> Tayyor workflow shabloni `Tools/workflow-templates/android-apk.yml` faylida ham bor (GitHub App tokenida `workflows` yozish huquqi bo‘lmagani uchun u yerga nusxa qilingan). Uni `.github/workflows/android-apk.yml` ga ko‘chirib qo‘yish mumkin.

### 4. Qurilmaga o‘rnatish

```bash
adb devices
adb install -r Builds/Android/UltimateFootball.apk
```

### 5. Release build uchun
- `Player Settings → Publishing Settings` da o‘z keystore va parollaringizni kiriting.
- `BuildCommands.BuildAndroid` hozircha development APK yaratadi, lekin ARMv7 (32-bit), IL2CPP, Vulkan/GLES3 va minSdk 26 sozlamalarini qo‘llaydi.
- Release APK uchun keystore sozlamalarini `PlayerSettings` dan qo‘lda kiriting yoki workflow’dagi secret’larni to‘ldiring.

---

## Test va tekshiruv

Loyihada besh qatlamli tekshiruv mavjud:

### 1. Semantic compilation check

```bash
./run.sh check
```

Quyidagilarni tekshiradi:
- Barcha `Assets/**/*.cs` fayllar kompilyatsiya bo‘lishi.
- `Assets/Tests/**/*.cs` EditMode va PlayMode testlari NUnit/TestRunner stub’lari bilan kompilyatsiya bo‘lishi.
- `UnityEngine`, `UnityEngine.UI`, `UnityEngine.Rendering` va `UnityEditor` API laridan to‘g‘ri foydalanish.
- Namespace konfliktlari, yetishmayotgan `using` lar, noto‘g‘ri argumentlar.

### 2. Headless gameplay check

```bash
./run.sh gameplay
```

Unity o‘rnatilmagan muhitda ham ishlaydi va quyidagilarni tekshiradi:
- 10 klub, 20 kishilik tarkib, 11 kishilik asosiy tarkib.
- Barcha tuzilmalar 11 ta slot va bitta darvozabonga ega.
- Career jadvali: 90 o‘yin, 18 tur, har bir klub 18 ta o‘yin.
- Tournament bracket: chorak final, yarim final, final.
- Match simulator natijalari taxminiy va deterministik.
- 11v11 match engine: 22 o‘yinchi, AI paslari, krosslar, zarbalar, possession va almashtirishlar.
- Offline 1v1: har jamoada bitta outfield va bitta darvozabon, AI zarba/pas/tackle, uch qiyinchilik, joystick/tugmalar, gol/kick-off, full-time va rematch.
- Runtime HUD qurilishi: canvas, scoreboard, o‘yin vaqti, stamina paneli, possession/attack indikatorlari, radar, statistika va 8 ta touch boshqaruv tugmasi.
- Full-time VICTORY/DEFEAT/DRAW, jamoa statistikasi, 1v1 AI difficulty va notch safe-area anchor larining headless tekshiruvi.
- HUD tugmalarining `MatchInput` bilan haqiqiy ulanishi, stamina/possession/attack indikatorlarining yangilanishi va virtual joystick.
- FrontEnd qurilishi: Main Menu, Play, Team Selection, Settings, Squad Management, Career, Tournament, Result va Controls ekranlari.
- Missing/null reference, font, `Button.onClick` va UI hierarxiya tekshiruvlari.
- Protsedural 3D stadion qurilishi (maydon, chiziqlar, darvozalar, tribunalar, kunduzi/tungi yoritish, tomoshabinlar) va fizika kollayderlari.
- To‘p fizikasi konfiguratsiyasi, 22 nafar o‘yinchi rig‘i, tana kollayderlari va match gameplay integratsiyasi.
- O‘yinchidan sakragan to‘pning `lastTouchPlayer`/`lastTouchTeam` atributsiyasi va maydon kollayderiga tegmasligi.
- Barcha 22 o‘yinchining mustaqil harakati, pozitsiya chegaralari va haqiqiy masofa bosib o‘tishi.
- Gol aniqlash, `GoalScored`/`ScoreChanged` eventlari va gol’dan keyingi kick-off restart.
- `MatchInput` ning real engine’ga ulanishi: pas, zarba, through ball, tackle, switch, skill, sprint va substitute.
- Multitouch virtual joystick: bitta barmoqni kuzatish, ikkinchi barmoqni e’tiborsiz qoldirish va mouse fallback.
- Match kamera: gol effect, replay boshlanishi/tugashi va lens qayta tiklanishi.
- Low/Medium/High grafika sifati: target frame rate, quality level, anti-aliasing, shadow distance, crowd zichligi (Low 45%, Medium 72%, High 100%) va o‘yinchi soyalari.
- Protsedural audio: crowd, cheer, whistle, kick/pass, post/net, menu music va volume boshqaruvi.
- Real TCP transport, network serializer, room matchmaking, lobby client/server, ready/start, reconnect, interpolation, server-authoritative movement va snapshot sync.

### 3. Headless EditMode testlari

```bash
dotnet run --project Tools/HeadlessEditModeRunner/HeadlessEditModeRunner.csproj -c Release
```

Unity o‘rnatilmagan muhitda `Assets/Tests/EditMode` testlarini NUnit/UnityEngine stub’lari bilan bajaradi. Bu real Unity Test Runner o‘rnini bosmaydi, lekin UI construction, audio va multiplayer mantiqini haqiqiy test sifatida ishga tushiradi.

### 4. Unity EditMode testlari

Unity o‘rnatilgan bo‘lsa:

```bash
./run.sh test
```

EditMode testlari real Unity uGUI, `Button`, `Canvas` va fizika komponentlari bilan ishlaydi.

`Assets/Tests/EditMode/` ichidagi testlar formaturalar, tarkiblar, match simulator, HUD va FrontEnd qurilishi, 22 nafar o‘yinchi rig‘i, to‘p fizikasi, multitouch joystick, kamera, stadion kollayderlari, audio va networkni tekshiradi:
- `GameplayDataTests.cs` — ma’lumotlar va match simulator.
- `MatchHudConstructionTests.cs` — scoreboard, vaqt, stamina, possession, attack, touch tugmalar, full-time natija/statistika va safe-area.
- `FrontEndConstructionTests.cs` — Main Menu, Play, Settings, Squad Management, Team Selection, Career va Tournament.
- `MatchPresentationConstructionTests.cs` — 22 o‘yinchi rig‘i, tana kollayderlari, to‘p fizikasi, stadion, multitouch joystick, mock joystick provider, gol/replay kamera va grafika sifati.
- `AudioConstructionTests.cs` — protsedural ovozlar, audio source’lar, volume boshqaruvi va stadion audio tag’lari.
- `NetworkConstructionTests.cs` — serializer, matchmaking, lobby client/server protokoli, reconnect, interpolation, client/server sync, offline transport va 2v2 player assignment.

### 5. Unity PlayMode testlari

`Assets/Tests/PlayMode/MatchPlayModeTests.cs` real Unity runtime’da ishlaydi:

- 22 o‘yinchining live match davomida harakatlanishi.
- Gol aniqlanishi, `GoalScored` eventi va kick-off restart.
- `MatchInput` tugmalarining live engine’ga ta’siri.
- `MockJoystickInputProvider` orqali joystick’ning live engine’da o‘yinchini harakatlantirishi.
- To‘pning o‘yinchi tanasidan sakrashi va `lastTouch` attributsiyasi.

PlayMode testlarini Unity Test Runner’da **PlayMode** yorig‘ini tanlab ishga tushiring. `run.sh test` avval headless testlarni, keyin Unity mavjud bo‘lsa Unity EditMode va PlayMode testlarini ishga tushiradi; Unity o‘rnatilmagan muhitda Unity qismi o‘tkazib yuboriladi.

> **Muhim:** `run.sh check` real Unity runtime emas, semantic va headless tekshiruvdir. Headless audio testlari ovozni real qurilmada eshitishni o‘rnini bosmaydi. Haqiqiy render, audio, PlayMode testlari va Android build uchun Unity Editor, Unity litsenziyasi va qurilma testi kerak.

---

## Git va .gitignore

Loyiha Git repository bilan to‘liq moslashtirilgan.

### Git da saqlanadigan fayllar
- `Assets/` — barcha source, scene, shader, material va `.meta` fayllar.
- `ProjectSettings/` — Unity project sozlamalari.
- `Packages/manifest.json` — package bog‘liqliklari.
- `Tools/**/*.csproj` — qo‘lda yozilgan tool loyihalari.
- `run.sh`, `run.bat`, `README.md`, `.gitignore`, `.gitattributes`.

### Git ga yuborilmaydigan fayllar
- `Library/`, `Temp/`, `Logs/`, `obj/`, `bin/`, `Builds/`.
- `UserSettings/`, `MemoryCaptures/`, `Recordings/`.
- `*.csproj`, `*.sln` (Tools dagilaridan tashqari).
- `*.apk`, `*.aab`, `*.unitypackage`.
- IDE fayllari: `.idea/`, `.vs/`, `.vscode/`.

### Tekshirish

```bash
git status
git check-ignore -v Library/ Temp/ Logs/ obj/ bin/
git check-ignore -v Assets/_Project/Scenes/Main.unity
```

`Assets`, `ProjectSettings`, `Packages` va `Tools` dagi manba fayllar ignore qilinmasligi kerak.

---

## Muammolarni hal qilish

### Unity sahnani magenta rangda ko‘rsatyapti
- `UF → Setup Project` menyusini bosing.
- `Assets/_Project/Settings/URP_Asset.asset` va `URP_Renderer.asset` yaratilganini tekshiring.
- Unity versiyasi `6000.0.61f1` ekanligini va URP `17.0.3` o‘rnatilganini tekshiring.

### `dotnet` topilmadi
- .NET 8 SDK ni o‘rnating.
- yoki `~/.dotnet/dotnet` mavjudligini tekshiring.
- `run.sh` `PATH` dan `dotnet` ni qidiradi, topilmasa `~/.dotnet` ga qaraydi.

### Android build ishlamayapti
- Unity Hub da **Android Build Support**, **OpenJDK**, **Android SDK & NDK Tools** o‘rnatilganini tekshiring.
- `Project Settings → Player → Other Settings → Android` da **IL2CPP** va **ARMv7 (32-bit)** tanlanganini tekshiring.
- `Logs/AndroidBuild.log` faylini ochib xatoni o‘qing.

### Unity paketlarini yuklamayapti
- `Packages/manifest.json` ichidagi versiyalarni tekshiring.
- Unity Hub da kerakli modullar o‘rnatilganini tekshiring.
- `Library/` va `Packages/packages-lock.json` ni o‘chirib, Unity ni qayta oching.

### `.meta` fayllar yetishmayapti
- Unity avtomatik yaratadi, lekin Git repository uchun ularni commit qilish kerak.
- Loyihada barcha `.cs`, `.shader`, `.asmdef` va papkalar uchun `.meta` fayllar mavjud.

---

## Keyingi bosqich

- [x] Professional audio: stadion ambience, crowd cheer, whistle, kick/pass, post/net, menu musiqasi va alohida volume boshqaruvi.
- [x] Multiplayer arxitekturasi: transport abstraksiyasi, server-authoritative match, snapshot interpolation, matchmaking, lobby client/server, reconnect va 2v2 uchun ko‘p player assignment.
- [x] Real TCP transport, lobby UI va standalone lobby/relay server.
- [ ] Server deployment, TLS/security hardening va Unity dedicated-server build.
- [x] Replay kamera tizimi: gol effect, `BeginReplay`/`EndReplay` va lens qayta tiklanishi.
- [ ] Ko‘proq liga va klublar, transfer va shartnoma tizimi.
- [ ] Android uchun performance profiling va battery optimizatsiyasi.
- [x] HUD va FrontEnd construction testlari (headless + Unity EditMode).
- [x] Unity PlayMode testlarini tayyorlash (22 o‘yinchi, gol/restart, MatchInput, mock joystick).
- [x] Joystick test provider va mock input tizimi (legacy Input + `MockJoystickInputProvider`).
- [x] Headless test kompilyatsiyasi: EditMode/PlayMode manbalari Unity o‘rnatilmagan muhitda ham tekshiriladi.
- [x] O‘yinchi tana kollayderlari, to‘p deflection fizikasi va `lastTouch` attributsiyasi.
- [x] Offline 1 VS AI rejimi: real MatchEngine AI, Easy/Medium/Hard, mobil boshqaruv, gol/kick-off, full-time va rematch.
- [x] 1v1 tactical AI: goal-side pressing, moving-carrier interception, to‘qli zarba tanlovi, pitch-boundary dribbling va goalkeeper distribution reset.
- [x] 1v1 adaptive mobil kamera va player/ball separation testlari.
- [x] Full-time natija/statistikasi, 1v1 AI difficulty yorlig‘i va dinamik mobil HUD safe-area.
- [ ] Unity Editor mavjud bo‘lganda 1v1 PlayMode testlarini ishga tushirish va AI/qiyinchilikni real physics’dagi his bilan sozlash.

---

## Kredit

- Klub nomlari real klublarga asoslangan, lekin barcha o‘yinchi ismlari, formalar, gerblar va stadion detallari ushbu loyiha uchun yaratilgan.
- Loyiha Unity 6, URP va C# asosida yozilgan.
- `Tools/UnityApiStubs`, `Tools/GameplayCheck` va `Tools/HeadlessEditModeRunner` Unity o‘rnatilmagan muhitda ham gameplay, audio va network mantiqini tekshirish uchun yaratilgan.

---

**Ultimate Football** — 11v11, real vaqtda, bitta sahnadan.
