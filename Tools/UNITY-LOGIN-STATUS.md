# 🔴 FALSE

**FALSE** — Unity login HTTP kodi: `401`

![Unity login: false](https://img.shields.io/badge/endpoint?url=https%3A%2F%2Fraw.githubusercontent.com%2Fkhusanchik17-alt%2Ffc-mobile%2Farena%2Fce2597c2-fc-mobile%2FTools%2Funity-login-status.json)

| Maydon | Qiymat |
| --- | --- |
| Natija | `false` |
| HTTP kodi | `401` |
| Xabar | Unity bu email+parolni rad etdi (401). Secret'lardagi qiymatlar noto'g'ri yoki hisob social login/2FA. |
| Tekshirilgan vaqt (UTC) | `2026-12-16T18:56:23Z` |
| Run | [Actions'da ochish](https://github.com/khusanchik17-alt/fc-mobile/actions/runs/49878036043) |

---

### Bu nima?

Bu sahifa [`Unity login check`](https://github.com/khusanchik17-alt/fc-mobile/actions/workflows/unity-login-check.yml) workflow'ining **oxirgi natijasi** asosida
avtomatik yangilanadi. `false` = Unity email + parolni rad etdi (secret'lar noto'g'ri,
yoki hisob Google/Apple orqali ochilgan, yoki 2FA yoqilgan). `true` = parol to'g'ri,
APK build qilish mumkin.

### `FALSE` bo'lsa nima qilish kerak

1. [id.unity.com](https://id.unity.com) ga shu email + parol bilan kiring — kirmasa, avval hisobni to'g'rilang.
2. [Settings → Secrets and variables → Actions](https://github.com/khusanchik17-alt/fc-mobile/settings/secrets/actions) da
   `UNITY_EMAIL` va `UNITY_PASSWORD` ni **Update** qiling (yangisini yaratmang), ikkalasini ham.
3. [Actions → Unity login check → Run workflow](https://github.com/khusanchik17-alt/fc-mobile/actions/workflows/unity-login-check.yml) ni bosing.
4. Shu sahifani yangilang → `TRUE` chiqishi kerak.

> Parolni hech qachon chatga / issue'ga yozmang.
