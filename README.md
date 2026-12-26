<img width="358" height="42" alt="microphone-demo" src="https://github.com/user-attachments/assets/45cc6dd0-bd8c-4bf0-95c2-6504ed1e09ab" />


# Windows-Microphone-Mute

Windows 11 için C# ve Windows Forms ile geliştirilmiş bir mikrofon susturma uygulamasıdır. Windows Core Audio üzerinden etkin ses girişlerini kontrol eder; mikrofon sesini kaydetmez.

## Özellikler

- Etkin mikrofon girişlerini tek işlemle susturur ve uygulamanın susturduğu girişlerin sesini yeniden açar.
- Sağ alttaki mikrofon kullanım simgesi göründüğünde simgeye tıklayarak susturma durumunu değiştirebilirsiniz. Susturulduğunda simge kırmızı görünür.
- Ctrl + Alt + M kısayoluyla aynı işlemi yapabilirsiniz.
- Kontrol penceresi mikrofonların durumunu gösterir ve bazı girişler denetlenemezse uyarır.
- Pencere kapatılsa da uygulama arka planda çalışır.

## Kullanım

1. [Releases](https://github.com/Cor3x39/Windows-Microphone-Mute/releases) sayfasından Windows-Microphone-Mute.exe dosyasını indirip çalıştırın.
2. Sağ alttaki mikrofon simgesine tıklayın, Ctrl + Alt + M kısayolunu kullanın veya kontrol penceresindeki düğmeye basın. Tekrar kullanarak susturmayı kaldırın.
3. Uygulamadan tamamen çıkmak için tepsi simgesine sağ tıklayıp Çıkış'ı seçin. Uygulama, kendisinin susturduğu girişleri yeniden açmayı dener.

İlk sürüm notuna göre uygulama çalıştırıldıktan sonra sonraki yeniden başlatmalarda otomatik açılır.

Kaynak kodu: [Source Code Updated](./Windows-Microphone-Mute-Source/). İngilizce açıklama: [English](#english).

## English

Windows-Microphone-Mute is a Windows 11 microphone toggle built with C# and Windows Forms. It controls active audio inputs through Windows Core Audio and does not record microphone audio.

### Features

- Mutes active microphone inputs together and restores inputs muted by the app.
- When the microphone usage icon appears at the bottom right of the taskbar, click it to toggle mute. The icon turns red when muted.
- Toggle with Ctrl + Alt + M or the control window, which shows input status and warns if some inputs cannot be controlled.
- Closing the window leaves the app running in the background. To exit, right-click its tray icon and choose Exit; the app attempts to unmute inputs it previously muted.

Download and run Windows-Microphone-Mute.exe from [Releases](https://github.com/Cor3x39/Windows-Microphone-Mute/releases). According to the first release notes, the app starts automatically after subsequent restarts.
