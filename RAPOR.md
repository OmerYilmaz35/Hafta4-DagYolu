# Hafta 4 Ödevi — Dağ Yolu Raporu (`RAPOR.md`)

**Ders:** Dijital Oyunlarda Yapay Zekâ  
**Ödev:** Dağ Yolu — Eğim Maliyete Dönüşüyor

![Hafta 4 Dağ Yolu Sahnesi](Screenshots/Hafta4_DagYolu.png)

## 1. Maliyet Modeli ve Uygulanan Özellikler
- **Eğim Maliyeti (`GridMap.SlopeCost`):**  
  $$c(s) = \begin{cases} 1 + k \cdot \left(\frac{s}{s_{\max}}\right)^2 & s \le s_{\max} \\ \infty & s > s_{\max} \end{cases}$$
  Varsayılan: $s_{\max} = 35^\circ$.
- **Gizmos Isı Haritası:** Düz hücreler yeşil ($c=1$), dik hücreler kırmızı, geçilemez ($s > 35^\circ$) hücreler siyah çizilir.
- **8 Komşuluk + Köşe Kesmeme + Oktil Sezgisel (`AStar.cs`):** Çapraz adımda ($\sqrt{2} \cdot c$) iki yan hücrenin de yürünebilir olması şarttır.
- **Eğime Göre Hız (`NpcGridChase.cs`):** Ajan hızı $v_{\text{etkin}} = v_{\text{taban}} / c(\text{hücre})$ olarak ölçeklenir; dik yamaçta belirgin biçimde yavaşlar.
- **Ek Görevler (+10):**
  1. **İkili Yığın (`MinHeap.cs`):** Açık liste $O(\log n)$ sürede çalışır.
  2. **Yokuş Yukarı Pahalı (`uphillExtraCost`):** Yükselti artışı olan geçişlerde ek maliyet uygulanır.
  3. **Yol Düzeltme (`AStar.SmoothPath`):** Gereksiz zikzak düğümler sadeleştirilebilir.

## 2. Deney 1: `k` Katsayısının Etkisi (Unity 6 Gerçek Ölçüm — Oktil Sezgisel, $s_{\max} = 35^\circ$)
| $k$ | Genişletilen Düğüm | Toplam Maliyet | Yol Uzunluğu (m) | En Büyük Eğim (°) | Gözlem |
|---|---|---|---|---|---|
| **0** | 191 | 36,14 | 73,0 | 33,2° | Eğim cezası yok; en kısa coğrafi rota (dik tepeden tırmanır) |
| **2** | 287 | 42,43 | 81,5 | 7,2° | Orta düzey kaçınma; dik yamaçlardan belirgin biçimde uzaklaşır |
| **8** | 273 | 45,56 | 87,1 | 3,8° | Yüksek eğim cezası; uzun ama neredeyse tamamen düz etek rotasını seçer |

## 3. Deney 2: Sezgisel Karşılaştırması (Unity 6 Gerçek Ölçüm — $k = 4$)
| Sezgisel | Genişletilen Düğüm | Toplam Maliyet | Yol Uzunluğu (m) | En Büyük Eğim (°) | En Ucuz Yolu Buldu mu? |
|---|---|---|---|---|---|
| **Oktil** | 288 | **44,11** | 82,6 | 6,6° | **Evet** (kabul edilebilir) |
| **Manhattan** | 169 | 45,07 | 80,3 | 10,2° | **Hayır** (abarttığı için 0,96 daha pahalı yolu seçti) |

## 4. Yorum: `k`'nın Etkisi ve Kabul Edilebilirlik
- **`k`'nın etkisi:** `k = 0` iken tüm yürünebilir hücrelerin maliyeti `1` olur ve A* yalnızca mesafeyi en aza indirerek $33{,}2^\circ$ eğimli tepeden doğrudan tırmanır (`73,0 m`). `k` büyüdükçe (`2 → 8`) dik hücrelerin maliyeti karesel olarak artar; bu da A*'ı daha uzun (`81,5 m → 87,1 m`) ama çok daha düz (`7,2° → 3,8°`) etek rotalarına yönlendirir.
- **Kabul edilebilirlik (Admissibility):** 8 komşuluklu bir ızgarada çapraz adımın minimum maliyeti $\sqrt{2} \approx 1{,}414$'tür. **Oktil** sezgisel $\max(\Delta x, \Delta y) + (\sqrt{2}-1)\min(\Delta x, \Delta y)$ gerçek kalan maliyeti asla aşmadığı ($h(n) \le h^*(n)$) için kabul edilebilirdir ve en ucuz yolu (`44,11`) garanti eder. **Manhattan** sezgisel ($\Delta x + \Delta y$) ise çapraz adımı $\sqrt{2}$ yerine $2$ sayarak gerçeği abartır; deneyde görüldüğü gibi daha az düğüm genişletmesine (`169` vs `288`) karşın en ucuz yolu kaçırıp daha pahalı (`45,07`) ve daha dik (`10,2°`) bir yol bulmuştur.
