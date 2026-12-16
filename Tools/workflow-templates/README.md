# Android APK workflow shabloni

`android-apk.yml` — `.github/workflows/android-apk.yml` fayliga qo'yiladigan tayyor workflow.

Bu sessiyaning GitHub App tokenida `workflows` yozish huquqi yo'q, shuning uchun workflow
faylini to'g'ridan-to'g'ri push qilib bo'lmadi. Shu sababli kod shu yerga nusxa qilindi.

## Qo'yish

1. GitHub → repo → **Add file / Edit file** orqali `.github/workflows/android-apk.yml` ni oching.
2. `android-apk.yml` mazmunini to'liq ko'chirib qo'ying va **Commit changes** bosing
   (yoki o'z kompyuteringizda `cp Tools/workflow-templates/android-apk.yml .github/workflows/android-apk.yml` qilib `git push` qiling).

## Kerakli secret'lar

Repository → **Settings → Secrets and variables → Actions**:

- `UNITY_EMAIL` — Unity ID email (parolli login; Google/Apple social login yaramaydi)
- `UNITY_PASSWORD` — Unity ID paroli (2FA o'chiq bo'lishi shart)

Ixtiyoriy: `UNITY_SERIAL` (Plus/Pro), `UNITY_LICENSE` (`.ulf`),
`ANDROID_KEYSTORE_NAME`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`.

`Invalid Credential (143.002)` / 401 xatosi chiqsa, secret'lardagi email/parol noto'g'ri,
hisobda 2FA yoqilgan yoki social login ishlatilgan bo'ladi. https://id.unity.com da shu
email/parol bilan brauzerdan kirib ko'ring, so'ng secret'larni yangilang.

## Ishga tushirish

**Actions → Android APK → Run workflow** yoki `v*` tag push qilish. Tayyor APK
run sahifasidagi **Artifacts → UltimateFootball-Android-APK** ichida bo'ladi.
