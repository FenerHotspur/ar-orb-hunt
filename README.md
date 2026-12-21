# AR KÜRE AVI (prototip)

**English:** AR Orb Hunt is an Android AR prototype. Look around with the phone camera and tap the coloured orbs floating in the air; rounds last 60 seconds, gold orbs give 5 points and consecutive hits build a streak bonus. Built with Unity 6000.6.9f1, AR Foundation and ARCore (C#). Setup: open the folder in Unity Hub, then use the **AR Kure Avi** menu (1 install packages, 2 Android settings + scene, 3 enable ARCore). Details in English: [AI_HANDOVER.md](AI_HANDOVER.md). The rest of this page is in Turkish.

Telefon kamerasıyla çevrene bak, havada beliren renkli kürelere dokun. 60 saniyede en yüksek skoru yap.

- Normal küre: 1 puan
- Altın küre: 5 puan (daha küçük, daha kısa süre durur)
- Art arda 3 isabet: seri bonusu başlar (3 = +1, 6 = +2, ...)
- Iskalayınca seri sıfırlanır. 2,5 saniye isabetsiz kalırsan da sıfırlanır.
- Tur ilerledikçe küreler daha sık çıkar. En iyi skor telefonda saklanır.

Ses ve efektler kodla üretilir (ayrı dosya yok). Arayüz şimdilik OnGUI ile çizildi; sonraki adımda uGUI veya UI Toolkit'e taşınmalı.

## Kurulum (Unity 6000.6.9f1, bir kerelik)

1. **Unity Hub > Add > Add project from disk** ile bu klasörü (`AR-Kure-Avi`) seç ve aç. İlk açılış birkaç dakika sürebilir.
   - Android'e derlemek için Hub'da bu Editor'e **Android Build Support** (OpenJDK ve SDK & NDK dahil) modülü kurulu olmalı.
2. Editor açılınca üst menüden **AR Kure Avi > 1) Paketleri Kur**. AR Foundation, ARCore ve Input System iner. Derleme bitene kadar bekle. Editor yeniden başlatma isterse Evet de.
3. **AR Kure Avi > 2) Android Ayarlarını Yap + AR Sahnesini Kur**. Sahneyi (`Assets/Scenes/ARKureAvi.unity`) ve Android ayarlarını kurar.
4. **AR Kure Avi > 3) XR Plug-in Management'ı Aç**. Android sekmesinde **ARCore** kutusunu işaretle.

## Editörde dene

`Assets/Scenes/ARKureAvi.unity` sahnesini aç ve Play'e bas. Kameradan görüntü gelmez, ama oyun döngüsünü test edebilirsin:
- Sol tık: dokunma
- Sağ tık basılı tutup sürükle: etrafa bak

## Telefonda dene

1. ARCore destekli bir Android telefon (Ayarlar > Geliştirici seçenekleri > USB hata ayıklama açık).
2. Telefonu USB ile bağla, **File > Build Profiles > Android > Build and Run**. İstersen **AR Kure Avi > 4) Android APK Derle** ile `Builds/ARKureAvi.apk` üret.

## Dosyalar

- `Assets/Scripts/OrbHuntGame.cs`: oyun döngüsü, girdi, spawn, puan, ses, arayüz
- `Assets/Scripts/Orb.cs`: tek küre (belirme, süzülme, sönme, patlama)
- `Assets/Editor/ARKureAviSetup.cs`: kurulum menüsü
- `screenshots/`: ekran görüntülerini buraya koy

## Notlar

- Bu proje Built-in render pipeline ile açılır, bu yüzden AR arka planı için ek bir ayar gerekmez. İleride URP'ye geçersen AR Background Renderer Feature'ı renderer'a eklemen gerekir.
- Dosyalar Unity açılmadan yazıldı. İlk açılışta bir derleme hatası çıkarsa konsol mesajını Claude'a yapıştır, birlikte düzeltelim.

## Handover documentation
Start with **AI_HANDOVER.md**. Also: PROJECT_STATUS.md · ARCHITECTURE.md · BUILD_INSTRUCTIONS.md · TESTING.md · DEVELOPMENT_GUIDE.md · ROADMAP.md · CHANGELOG.md · CONTRIBUTING.md.

Licence: all rights reserved by the owner (FenerHotspur) unless a file says otherwise. Public repository.

