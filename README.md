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
- **Mobil target:** ARM64, IL2CPP, Android 8.0 (API 26)+

O‘yin uchta rejimni o‘z ichiga oladi:

1. **Quick Match** — ikkita klubni tanlab, darhol o‘yin o‘ynash.
2. **Career** — to‘liq davra tizimli liga mavsumi, turnir jadvali va chempionlik.
3. **Tournament** — 8 klublik nokaut turniri: chorak final, yarim final va final.

---

## Asosiy imkoniyatlar

### 11v11 match tizimi
- Har bir jamoa uchun 11 nafar asosiy o‘yinchi va 7 nafar zaxira o‘yinchisi.
- 4-3-3, 4-4-2, 4-2-3-1, 3-5-2 va 4-1-4-1 tuzilmalari.
- To‘liq 90 daqiqalik match, qo‘shilgan vaqt, tanaffus va ikkinchi bo‘lim.
- Gol, burchak to‘pi, darvoza to‘pi, aut, erkin zarba va penalti qoidalarini qayta ishlash.
- Ofsayd, sariq/qizil kartochka, xato va penaltilar seriyasi.
- Uchta almashtirish; AI charchagan o‘yinchilarni avtomatik almashtiradi, foydalanuvchi `V` tugmasi bilan almashtirish so‘rov yuboradi.

### O‘yinchi AI
- Jamoa darajasidagi `TeamBrain`: pozitsion shakl, bosimchi va ikkinchi bosimchi tayinlash, himoya chizig‘i.
- Individual `PlayerBrain`: to‘p bilan harakat, pas tanlash, keng qanotdan kross, zarba, himoya, erkin to‘pni olish, hujumkor yugurish.
- Darvozabon AI: burchakni toraytirish, penalti maydonchaga chiqish, sho‘ng‘ish, to‘pni qaytarish va darvozadan uzatish.
- Qiyinchilik darajasiga qarab AI reaksiya tezligi, pas/ Zarba aniqligi va bosim intensivligi o‘zgaradi.

### To‘p fizikasi
- `Rigidbody` asosidagi haqiqiy to‘qnashuvlar.
- Kvadratik havo qarshiligi, Magnus effekti (to‘p aylanishi), rolling friction.
- To‘pning egallanishi, dribling, pas, zarba va darvozabon ushlashi.
- Maydon chetlarida avtomatik qayta boshlash (aut, burchak, darvoza to‘pi).

### 3D va vizual
- Runtime da quriladigan to‘liq 3D stadion: tribunalar, tom, yoritish, reklama taxtalari, bayroqlar.
- Protssedural maydon, chiziqlar, darvoza to‘ri va darvozalar.
- 14 suyakdan iborat protsedural o‘yinchi rig‘i: yugurish, pas, zarba, sho‘ng‘ish, nishonlash animatsiyalari.
- Tomoshabinlar instanced render orqali chiziladi.
- URP uchun maxsus crowd va sky shaderlari.

### UI va o‘yin oqimi
- Runtime uGUI: asosiy menyu, klub tanlash, match HUD, radar, real-time statistika (possession, zarbalar, paslar, krosslar, burchaklar, xatolar, almashtirishlar), xabarlar, pauza, yakuniy natija.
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
| Test | Unity Test Framework `1.4.5` + headless .NET check |
| Mobil build | Android IL2CPP, ARM64 |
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
│   │       ├── Core/                   # Constants, save system, service registry
│   │       ├── Data/                   # Clubs, squads, formations, career, tournament
│   │       ├── Match/                  # MatchEngine, clock, restarts, substitutions
│   │       ├── Presentation/           # Bootstrap, HUD, camera, input, stadium
│   │       ├── Rendering/              # Runtime material library
│   │       ├── Simulation/             # Ball, PlayerAgent, PlayerRig, PlayerAnimator
│   │       └── UF.Gameplay.asmdef      # Runtime assembly definition
│   └── Tests/
│       └── EditMode/
│           ├── GameplayDataTests.cs
│           └── UF.EditModeTests.asmdef
├── Packages/
│   └── manifest.json
├── ProjectSettings/
│   ├── ProjectSettings.asset
│   ├── ProjectVersion.txt
│   └── EditorBuildSettings.asset
├── Tools/
│   ├── UnityApiStubs/                  # Compile-time UnityEngine stubs
│   ├── UnityCompilationCheck/           # Semantic compilation check
│   ├── GameplayCheck/                   # Headless 11v11 gameplay smoke test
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
- Unity o‘rnatilmagan muhitda ham `run.sh check` ishlaydi: u semantic kompilyatsiya va headless gameplay testini ishga tushiradi.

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
- Asosiy menyudan **Quick Match**, **Career** yoki **Tournament** ni tanlang.

### 2. macOS / Linux

```bash
# Default: semantic compilation + headless gameplay check
./run.sh

# Faqat gameplay smoke test
./run.sh gameplay

# Unity o‘rnatilgan bo‘lsa, Unity EditMode testlari
./run.sh test

# Unity batch mode da kompilyatsiya
./run.sh unity-check

# Android APK yaratish
./run.sh build-apk

# Loyihani Unity Editor da ochish
./run.sh open

# Build artefaktlarini tozalash
./run.sh clean

# Hammasi: check + unity-check + test + build-apk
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

### 3. Qurilmaga o‘rnatish

```bash
adb devices
adb install -r Builds/Android/UltimateFootball.apk
```

### 4. Release build uchun
- `Player Settings → Publishing Settings` da o‘z keystore va parollaringizni kiriting.
- `BuildCommands.BuildAndroid` hozircha development APK yaratadi.
- Release APK uchun keystore sozlamalarini `PlayerSettings` dan qo‘lda kiriting yoki build metodini kengaytiring.

---

## Test va tekshiruv

Loyihada uch qatlamli tekshiruv mavjud:

### 1. Semantic compilation check

```bash
./run.sh check
```

Quyidagilarni tekshiradi:
- Barcha `Assets/**/*.cs` fayllar kompilyatsiya bo‘lishi.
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
- Runtime HUD va FrontEnd UI qurilishi (canvas, scoreboard, radar, statistika, menyu).
- Protsedural 3D stadion qurilishi (maydon, chiziqlar, darvozalar, tribunalar, yoritish, tomoshabinlar).

### 3. Unity EditMode testlari

Unity o‘rnatilgan bo‘lsa:

```bash
./run.sh test
```

`Assets/Tests/EditMode/GameplayDataTests.cs` ichidagi testlar formaturalar, tarkiblar va match simulatorni tekshiradi.

> **Muhim:** `run.sh check` real Unity runtime emas, semantic va headless tekshiruvdir. Haqiqiy render, audio va Android build uchun Unity Editor va qurilma testi kerak.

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
- `Project Settings → Player → Other Settings → Android` da **IL2CPP** va **ARM64** tanlanganini tekshiring.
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

- [ ] Audio: stadion ovozi, to‘p zarbasi, muxlislar reaksiyasi.
- [ ] Replay: gol va muhim lahzalarni qayta ko‘rsatish.
- [ ] Ko‘proq liga va klublar, transfer va shartnoma tizimi.
- [ ] Onlayn multiplayer prototipi.
- [ ] Android uchun performance profiling va battery optimizatsiyasi.
- [ ] Unity EditMode/PlayMode testlarini kengaytirish.

---

## Kredit

- Klub nomlari real klublarga asoslangan, lekin barcha o‘yinchi ismlari, formalar, gerblar va stadion detallari ushbu loyiha uchun yaratilgan.
- Loyiha Unity 6, URP va C# asosida yozilgan.
- `Tools/UnityApiStubs` va `Tools/GameplayCheck` Unity o‘rnatilmagan muhitda ham gameplay mantiqini tekshirish uchun yaratilgan.

---

**Ultimate Football** — 11v11, real vaqtda, bitta sahnadan.
