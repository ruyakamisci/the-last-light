# The Last Light • Final sunumu

> **Bu depo tek başına eksiksiz çalışmaz.** İki Unity Asset Store paketi, sekiz ElevenLabs ses dosyası, API anahtarları ve hazır Windows sürümü depoda yer almaz. Ayrıntılar için [README](README.md#what-is-not-included) ve [THIRD_PARTY_NOTICES](THIRD_PARTY_NOTICES.md) dosyalarına bakın.

## Sunumdan önce

1. **Eksik dosyaları tamamlayın.** `Assets/BluBlu Games` ve `Assets/Hatogame_new` paketlerini Unity Asset Store'dan kendi hesabınızla ekleyin; bu paketler zorunludur. Ses dosyaları isteğe bağlıdır. Ses ekleyecekseniz README'deki dosya adlarını kullanın ve projeyi Unity'de açmadan önce yerleştirin.
2. **Backend'i kurun.** Depo kökünde PowerShell açın. Python 3.11 gerekir. Kurulum bir kez yapılır:

```powershell
Set-Location .\TheLastLightBackend
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
Copy-Item .env.example .env
```

   `.env` dosyasına kendi `GROQ_API_KEY`, `ELEVENLABS_API_KEY` ve `ELEVENLABS_VOICE_ID` değerlerinizi yazın. Bu değerleri kaynak depoya veya oyun dağıtımına eklemeyin.
3. **Backend'i başlatın.** `TheLastLightBackend` klasöründe aşağıdaki komutu çalıştırın ve sunum boyunca terminali açık tutun. İnternet bağlantısını ve servis kotalarını önceden kontrol edin.

```powershell
.\.venv\Scripts\python.exe -m uvicorn main:app --host 127.0.0.1 --port 8000
```

4. **Sahneyi açın.** Proje kökü `The Last Light/The Last Light`. Unity 6000.0.84f1, URP 17.0.4 ve Windows x64 Mono kullanılıyor. `Assets/Scenes/ForestGame.unity` sahnesini tek başına açın. **The Last Light → Validate ForestGame** Edit Mode kontrolü müzik, ambiyans ve üç kurt sesini de arar. Bu beş dosya yoksa kontrol bağlantı hatası verip durur ve erişim testlerine geçmez. Önceki entegrasyon aracını tekrar çalıştırmanız gerekmez.
5. **Akışı deneyin.** **Play** ile menüye girin. **Yolculuğa Başla** önce üç sayfalık hikâye kitabını açar. Kitap bitince veya atlanınca giriş diyaloğu başlar. İyi niyetli bir cevapla ormana girebildiğinizi doğrulayın. Başlangıç kararı için yerel `/chat` servisi ve Groq erişimi zorunludur. Ruhun sesi `/tts` üzerinden ElevenLabs ile üretilir; ElevenLabs ayarları yoksa cevaplar yalnızca metin olarak görünür.
6. **Windows sürümü gerekiyorsa kendiniz derleyin.** Build Profiles içindeki Windows hedefinde yalnızca ForestGame etkin olmalı. Özel bir profilin ayrı sahne listesi varsa global listeyi kullanın. Boş bir çıktı klasörü seçin. Sürümü taşırken EXE ile birlikte `The Last Light_Data`, `MonoBleedingEdge`, UnityPlayer.dll ve diğer çalışma dosyalarını da taşıyın. Backend ve anahtarlar Windows uygulamasının içinde bulunmaz; oyun yine yerel backend'e ihtiyaç duyar.

## Oyun akışı

| Kontrol | İşlev |
| --- | --- |
| WASD ve fare | Yürüme ve bakış |
| M | Büyük haritayı açma ve kapatma. Harita açıkken oyun zamanı durur. |
| ESC | Serbest dolaşımda duraklatma. Harita veya ayarlar açıksa geri dönüş. Diyalog ve bulmaca kendi çıkış kurallarını kullanır. |
| T | Giriş tamamlandıktan sonra ruhla konuşma |
| E | Kadim Ağaç'a 3 metre içinde her basışta bir öz aktarma |
| ESC → Konumu Sıfırla | İlerlemeyi koruyarak başlangıç açıklığına dönme |
| ESC → Ana Menü | Onaydan sonra mevcut oyunu sona erdirme |

Ses ayarlarına hem ana menüden hem duraklatma menüsünden ulaşılır. Beş kanalın düzeyi `PlayerPrefs` ile saklanır. Ayarlardan **Geri** veya ESC ile çıkın. Ses dosyaları eklendiyse müzik ve ambiyansı ana menüde, kurt seslerini kurt karşılaşmasında kontrol edin. NPC sesi için ElevenLabs ayarları gerekir.

Altın baklavalar ilk dört özü, altın merkezli mor yıldız Simya özünü gösterir. Parşömen rengi ok oyuncuyu, adaçayı yeşili işaret ağacı gösterir. İlk dört sınav herhangi bir sırada yapılabilir. Simya için eldeki ve ağaca aktarılmış özlerin toplamı en az dört olmalı. Kurt sınavı kaybedilirse taşınan bir öz başlangıç açıklığındaki güvenli noktalardan birine döner. Kaybedilen özü ikinci kez bulmaca çözmeden alabilirsiniz. Beşinci aktarım zafer ekranını açar.

## Harita görselini değiştirme

`Assets/Resources/UI/ForestMap.png` adıyla bir adet kare görsel ekleyin. İçe aktarma ayarları otomatik yapılır. Üzerine çizmek için depo kökündeki `HaritaSablonu.png` ölçekli şablondur; noktalar yalnızca konum rehberidir, final çizime eklemeyin. Kenarlık veya dış boşluk eklemeyin. Tam Terrain alanı 250 × 250 metredir. Sol alt köşe X/Z = (−125, −125), sağ üst köşe (+125, +125), yukarı yön +Z. Oyuncu, özler ve ağaç kodla çizilir. Final çizim yerleştirildi; değiştirmek için aynı adla üzerine kaydedin. Görsel yoksa iki harita aynı geçici yükseklik dokusunu kullanır. İkinci kamera veya Inspector bağlantısı gerekmez.

## Sahnede kontrol edilecek noktalar

| Hedef | X | Y | Z | Kadim Ağaç'a uzaklık |
| --- | ---: | ---: | ---: | ---: |
| Başlangıç | 0 | 1 | 0 | 9,7 m |
| Ayna | −47 | 1,31 | 13,5 | 47,2 m |
| Rün | −13,5 | 31,244 | 65 | 64,0 m |
| Taş | −38 | 1,31 | −29,5 | 54,6 m |
| Hafıza | 32 | 1,31 | 49 | 50,7 m |
| Simya | 40 | 1,31 | −24 | 52,3 m |
| Kadim Ağaç | 0 | 2 | 9,673 | 0 m |

Mesafeler yükseklik farkını içeren düz çizgi uzunluklarıdır. Rün taşlarına ulaşmak için ağacın batısından kuzeye çıkan kumlu patikayı takip edin. Öz, tepedeki taşların girişinde. Simya özü güneydoğu patikasında altın-beyaz çekirdeği, mor halesi ve kıvılcımlarıyla ayırt edilir.

Editor kontrolü yarım metrelik aralıklarla eğimi, zemin boşluklarını ve oyuncu kapsülüne engel olan çarpıştırıcıları tarar. Kumlu patikadaki tırmanış için 50° sınırını kullanır. Yeniden doğma noktalarının eğim sınırı 32° olarak korunur.

## Çevre tasarımı

| Bölge | Öz | Görsel kimlik |
| --- | --- | --- |
| Kadim Harabeler | Rün | Mor rün taşları, kırık sütunlar |
| Işık Koruluğu | Ayna | Altın kristaller, kıvrımlı altın kemer, çiçekler |
| Taş Geçit | Taş | Sütunlu geçit, turuncu mangallar |
| Unutulmuş Koruluk | Hafıza | Dev mavi mantarlar, devrik ağaç |
| Simya Mabedi | Simya | Kadim sunak, yeşil alev, sarmaşıklı sütunlar |

Başlangıçtaki yön direği beş bölgeyi gerçek yönlerinde gösterir. Patika girişlerinde tabela, yol boyunca bölge renginde fenerli rün taşları vardır. Kadim Ağaç'ın söğüt modeli ve konumu aynıdır; aktarılan her öz ışığını hafifçe artırır.

Bütün eklemeler sahnedeki `ForestRegions` kökü altındadır ve sahneye kaydedilmiştir. Kurucu menüyü çalıştırmanız gerekmez. Gerekirse **The Last Light → Çevre Tasarımı** altından yeniden kurulabilir veya kaldırılabilir. Kaldırma; sis, ay ışığı ve gökyüzünü eski değerlerine döndürmez.

## Hikâye kitabı

Resimleri `Assets/Resources/UI/Story/` klasörüne `Page1`, `Page2` ve `Page3` adıyla (PNG veya JPG) ekleyin. Final çizimler yerleştirildi (4:3, 1448 × 1086). Oran korunur, kırpma yapılmaz. İçe aktarma ayarları otomatiktir. Eksik sayfa yalnızca metniyle görünür. Alt metinler `ForestStory.cs` içindeki `Captions` listesindedir; metin resmin içindeyse satırı boş bırakın. Sağ ve sol ok sayfa çevirir, ESC atlar.

## Aydınlanma

Orman, eldeki ve ağaca aktarılmış özlerin toplamına göre aydınlanır: başlangıçta gece, üçüncü özde sisli şafak, beşinci özde altın sabah. Kurda öz kaybedilirse yumuşakça kararır. Renkler `ForestAtmosphere` bileşenindeki `Dawn` ve `Golden` alanlarından, başlangıç gecesi sahnenin Lighting ayarlarından değişir.

## Ormanın Ruhu

Tül beden, sahnedeki `ForestSpirit` nesnesinin `SpiritVeil` bileşeniyle oyun başlarken oluşur; Edit Mode'da yalnızca eski küre görünür. Saydamlık, emisyon ve çekirdek boyutu bu bileşenden ayarlanır. Bileşeni kapatmak eski küre görünümünü geri getirir.

## Hikâye anlatımı

Oyun, üç sayfanın sesini `Assets/Resources/Audio/Story/` klasöründeki `Page1.mp3`, `Page2.mp3` ve `Page3.mp3` dosyalarından okur. Bu dosyalar depoda yer almaz; yoksa hikâye kitabı sessiz çalışır. Dosyalar eklendiğinde anlatım için oyun sırasında backend veya ElevenLabs kullanılmaz. `ForestStory.cs` içindeki bir metin değişirse o sayfanın sesi de `/tts` üzerinden yeniden üretilip aynı adla değiştirilmelidir.
