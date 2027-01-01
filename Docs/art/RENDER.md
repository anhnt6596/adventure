# Render 3D

Hệ render 3D thật của game: ánh sáng, bóng, sương như URP Lit. Gallery đã chạy hệ mới; trận đổi dần.

## Vì sao đổi

Hệ cũ làm cho sprite: hướng nắng gán sẵn (`ShadowSun`), bóng là bản sao mesh ép dẹt xuống đất
(`MeshShadow`) nên không đổ lên khối khác, model tô 3 dải màu (`Battle/BandedLit` CG, không nhận bóng),
sương là tấm phủ màn hình (`Fog`, `BorderFog`) chiếu xuống mặt đất nên phủ sai lên model cao và thân tàu.
Các thứ đó đã xoá.

Khu đánh nhau vẫn phẳng ở mức 0, lưới ô giữ nguyên. 3D chỉ là cảnh xung quanh và hình của tàu.

## Hai giai đoạn

- **Gallery** (`Gallery.unity`, `ModelGallery`) là nơi duyệt model dưới ánh sáng thật: nền phẳng, không map. Dùng hệ
  mới bên dưới (`Game/*`).
- **Trận** trên đảo mèo 1 dựng lại giống hệt Gallery: đảo, biển và tàu chó của Gallery thay cho hình của map; ánh
  sáng, ambient, sương, góc camera và mức zoom như Gallery. Vào trận là cảnh tàu
  cập bến ([BATTLE.md](../design/BATTLE.md#mở-trận)). Hệ chuyển tiếp cũ (`Battle/*`, `DayNightLighting`) để nguyên, đảo không dùng.
- Thử nghiệm hình ảnh (ánh sáng, shader, model mới) chỉ áp vào Gallery cho tới khi user duyệt. Hệ cũ (fog 2D...) không
  xoá, chỉ ngừng dùng.

## Ánh sáng (Gallery)

- Ánh sáng, ambient và sương lấy theo mockup web (`ui-mockups/cat-island.html`): đèn trắng 1.6 và hemisphere 1.1 (trời
  trắng, đất `#88aa77`) của three.js, chia π ra đơn vị Unity: đèn 0.509; ambient trời 0.35, đất 0.35 × `#88aa77`
  (tuyến tính); sương `#9fd3ee`, 40–100, cũng là màu nền camera.
- Một Directional Light trong scene là mặt trời. Hướng đặt trong scene là vị trí lúc cao nhất trong ngày (hiện
  `(64.3, 68.3, 0)`, để lúc mở Gallery 10h nắng chiếu đúng hướng mockup); thanh giờ cho mặt trời đi cung từ đông
  sang tây, đêm thì hạ cường độ đèn và ambient.
- Ambient kiểu Trilight (trời, chân trời, đất) của Lighting settings; shader đọc qua `SampleSH`.
- Fog linear của URP.
- Model hiện trong UI có đèn riêng, dịu và chủ yếu là ambient, không theo giờ hay cảnh phía sau.
- Cảnh mở đầu ngoài khơi và mọi trận ban ngày dùng chung một bộ ánh sáng (nắng, bóng, ambient, sương), không
  đổi giữa chừng; trận ở cảnh khác thì theo mục "Cảnh của trận" bên dưới. Độ sáng nắng, màu ambient và màu sương lấy đúng nắng trưa của bảng màu đảo chó; riêng độ mạnh ambient là 0.55, để mặt quân quay lưng với nắng không bị tối. Chỉnh thì chỉnh một chỗ, tất cả đổi theo. Hai cảnh mở đầu có bầu trời và vài đám mây to ở xa.
- Trận trên đảo có nền trời và 3 đám mây ở xa sau đảo. Camera trận nhìn xuống nên chỉ thấy lúc tàu vào và lúc camera
  theo chưởng. Mặt trời thấp luôn ở đúng phía nắng chiếu tới, tức sau lưng tàu, nên chỉ thấy khi camera quay về phía tàu. Riêng trận đầu nắng và chỗ thấy mặt trời đặt riêng ([FTUE.md](../design/FTUE.md)).
- Mở Gallery là 10h (`ModelGallery.startHour`).
- Nút **Lighting** trong Gallery chỉnh trực tiếp: độ cao, hướng, cường độ, màu, độ đậm bóng của mặt trời; 3 màu
  ambient; fog. "Log values" in số ra Console để chép vào scene.

## Shader (`Assets/_Project/Rendering/Shaders`)

Mọi bề mặt tính sáng như URP Lit: `GameLit.hlsl` gọi `UniversalFragmentPBR` (smoothness 0.2, không metallic mặc
định), ambient `SampleSH`, bóng thật, fog. Không có shader nào tự chế cách sáng riêng: cần thêm loại bề mặt thì
viết shader mới trên `GameLit.hlsl` + `GameLitPasses.hlsl`, không sửa cách tính sáng cho riêng nó.

- **Số màu**: như mockup web (three.js), con số màu chính là albedo tuyến tính, không qua chuyển sRGB. Màu vertex
  dùng nguyên; màu của material (`_BaseColor`, `_SideColor`) được Unity đổi sRGB→tuyến tính nên shader đổi ngược
  lại (`GameAuthoredColor`). Ảnh (texture) vẫn là sRGB như thường.
- **Pháp tuyến mặt phẳng**: góc khối gộp thành một đỉnh (`FlatMesh`, MODELS.md "Joined corners"), nên pixel tự tính pháp
  tuyến của mặt từ độ dốc vị trí (`GameNormal`), tính trên vị trí so với camera vì studio UI và sảnh nằm rất xa gốc toạ
  độ. Pass bóng tách lại pháp tuyến từng mặt để bias như cũ. Shader mới có pháp tuyến phải đi qua `GameVertexNormal`,
  `GameNormal` và `GameShadowPositionCS`; mesh đã gộp không dùng được với shader khác có tính sáng (URP Lit).
- `Game/Figure`: model Blender, màu vertex, alpha 0 lấy `_SideColor`; `_Flash`, `_Fade`.
- `Game/Block`: khối code dựng, `_BaseColor`.
- `Game/BlockClear`: khối trong suốt (chó thạch), độ trong là alpha của `_BaseColor`.
- `Game/Cloth`: vải có hình (buồm, cờ): `_BaseMap` dán lên `_BaseColor`.
- `Game/Ground`: nền và mặt biển (alpha blend).
- Đều có ShadowCaster, DepthOnly, DepthNormals, SRP Batcher; `_Fade` dither cả bóng.

Material là file asset trong `Rendering/Materials/Resources/Look/`, code nạp bằng `AssetService.Get`, không tạo
material bằng `Shader.Find`. Material đổi theo màu (Block) thì nhân bản từ asset gốc của nó.

## Bóng

- Bóng thật URP, bóng mềm. PC: 4 cascade, 4096. Mobile: 2 cascade, 2048. Khoảng cách bóng 50.
- Khối của figure: `shadow: false` thì không đổ bóng. Model từ BlockBake: mesh `#` chỉ đổ bóng, mesh `@` chỉ hiện.
- Trên tàu, mảnh nằm phẳng, nằm dưới hoặc ôm sát thân thì không đổ bóng: nắp hầm, cửa, ván, neo, xích, bánh lái, vô lăng.
  Đặt trong `ship-tile.js`; vào FBX tên mảnh có `~` ở cuối, `ModelImport` tắt bóng lúc import.

### Nhận bóng

**Quy tắc: chỉ mặt đất và công trình tĩnh nhận bóng.** Quân lính, item, hiệu ứng, đạn chỉ đổ bóng, không nhận.
Quy tắc này chỉ nói về nhận.

- Nhận: mặt đất, tường, nhà, công trình (tháp, trại, rào), và trên tàu là các mặt lớn: sàn, mái, thảm, cửa hầm,
  cầu thang, bệ quân thủ, ván ra đường, mạn tàu, tường, mảng dán phẳng trên tường (cửa, cửa sổ, biển, cờ treo).
- Không nhận: mọi quân lính và figure (kể cả chó trên tàu), item, rương, đạn, hiệu ứng; trên tàu: lan can, cột,
  buồm, cờ, đèn, bàn ghế, thùng, dây, neo.
- Phần lưng chừng: quyết theo kích thước trên màn hình.

Cách làm (không làm cách khác):

- URP bỏ qua `Renderer.receiveShadows`; nhận hay không nằm ở material (keyword `_RECEIVE_SHADOWS_OFF`).
- Mỗi loại có một cặp asset trong `Look/`: `Figure` / `FigureNoShadows`, `Block` / `BlockNoShadows`, `Cloth` /
  `ClothNoShadows`. Bản `NoShadows` bật sẵn keyword trong file, để bản build giữ biến thể đó.
- **Model Blender:** ô material mang đúng tên asset `Look` nó dùng. `lib.Figure(..., base=...)` chọn ô mặc định
  (`Figure` hay `FigureNoShadows`); `box(takes=True)` đặt mặt vào ô `Figure`, `box(picture=True)` vào
  `ClothNoShadows`. `ModelImport` gắn mỗi ô vào `Look/<tên ô>.mat` lúc import, nên prefab FBX ra là đã đúng
  material. Con tàu: ô mặc định `ShipPaintNoShadows`, mặt lớn đánh dấu `takes` trong `ship-tile.js`.
- **Dựng bằng code:** `BlockFigure.Cube` mặc định không nhận bóng (`BlockNoShadows`); chỉ builder của công trình
  tĩnh (DogKeep, CatFort, Kennel, ArcherHut, GatlingPost, MortarPit, Palisade) truyền `takesShadows: true`.
  `BlockFigure.Material(color, takesShadows)` bắt buộc ghi rõ.
- Cấm: dò tên object hay tên ô lúc chạy, quét renderer để đổi material, nhân bản material để tắt bóng.

## Gộp mesh

Bắt buộc. Mỗi figure gộp các khối thành một mesh, phần chuyển động (ván cầu, buồm, cột buồm, tay chân) để tách riêng.
Không gộp thì riêng con tàu khoảng 1500 khối, đổ bóng còn nhân đôi số lần vẽ.

## Sương (fog)

Chỉ để nhìn. Sương có logic gameplay là chuyện khác, làm sau, không thuộc thời tiết.

- Sương theo khoảng cách của URP (linear, `MixFog`), tính từng pixel trong shader. Mặc định bắt đầu 40, hết 100:
  khu đánh nhau rõ, chỉ cảnh xa nhạt đi.
- Sương viền map: dày dần trong `edgeFogCells` ô cuối, kín ở mép map (`MapEdgeFog.hlsl`), thay cho tấm `BorderFog`.
  Shader `Game/*` áp qua `GameFog`.
- Đảo mèo: sương làm mới, chỉ theo độ xa so với camera (xa cam thì mờ), lượng sương tăng theo bình phương (gần rõ hơn,
  xa vẫn dày như cũ). Không dùng sương viền map của game cũ (`MapEdgeFog` vẫn giữ, chỉ không dùng cho đảo).
- Màu nền camera = màu sương, nên cảnh tan vào nền. Các cảnh cine có bầu trời: chân trời đúng màu sương để biển tan
  vào trời, lên cao xanh đậm dần, mặt trời ở phía nắng chiếu nhưng hạ thấp để lọt vào khung hình, và mây khối 3D: to,
  ở cao, mỗi khung hình chỉ hai ba đám. Sảnh bình thường không có trời hay mây vì camera không bao giờ thấy.
- Chưa làm: sương theo độ cao sát mặt nước, tấm mù trôi ngoài rìa.

## Ngày đêm

- Bảng màu theo giờ (`DayLightConfig`, `Configs/Day Light.asset`): màu và cường độ đèn, màu trời, màu đất, cường độ
  hemisphere, màu sương; chuyển mượt giữa các mốc. Ban ngày (giờ trận, 11h) đúng giá trị mockup.
- **Combat**: theo cảnh của chapter (mục "Cảnh của trận"), cố định trong cả trận.
- **Lobby (đảo)**: bảng màu riêng (`Resources/DayLights/DayLightIsland`), đứng ở 12h, nắng trưa rực. Cảnh về đảo lần
  đầu cũng ở đúng giờ và ánh sáng đó, không đổi giữa chừng.
- Phần đồng hồ dùng lại `DayNightClock`. Màn tối phủ cảnh cũ (`LightManager`, `ShadowMask`) không còn được
  điều khiển; trong trận nó để trắng, không đổi gì.

## Cảnh của trận

- Mỗi chapter có một cảnh, bản đồ và trận cùng theo nó: nắng, đêm, trăng tròn, mưa, mưa đêm, tuyết, tuyết đêm. Hoàng hôn, cực quang, núi lửa mới có
  trên bản đồ; trận của chúng đang là ban ngày.
- Một cảnh cho: màu và độ mạnh của mặt trời hay mặt trăng, màu lấp bóng tối, sương, màu trời, trăng, ánh sáng rơi trên biển, mưa, tuyết. Số nằm ở
  `Resources/DayLights/BattleLights`, chọn bằng mắt trong demo (`ui-mockups/cat-island.html`, màu ở `battle-light.js`). Nắng không có dòng ở đó: nó là
  nắng trưa của đảo chó.
- Cảnh tuyết thay cây và đất của đảo, dáng đảo nào cũng được: cây "Thông tuyết", đất "Tuyết trắng". Không phủ trắng mọi mặt ngửa bằng shader: cầu và sàn tàu
  mất đường ô.
- Mưa và tuyết là một mesh, tự rơi trong shader, quanh chỗ camera nhìn.
- Thử cảnh bất kỳ: DogvsCat/Cheats/Stages, "Scene of the next battles".

## Thời tiết

Mưa và tuyết trong trận: mục trên. Dưới đây là phần chưa làm.

- Kiểu: âm u, sương dày.
- Bóng mây thỉnh thoảng trôi qua đất và biển: độ đậm, lượng mây, hướng và tốc độ nằm trong bảng màu theo giờ. Hiện chỉ đảo sảnh có.
- Mỗi kiểu là một bộ chỉnh đè lên bảng màu ngày đêm: tối hơn, sương dày hơn, hạt mưa, mặt đất ướt sẫm màu, mặt nước gợn mưa.

## Mặt nước

Biển của trận, của đảo sảnh và của cảnh mở đầu là một hệ thống (`DepthSea`), vẽ y mockup (`Docs/ui-mockups/sea-depth.js`): số ở hai bên phải khớp nhau.

- **Không có mesh nước hay mesh đáy biển.** Một tấm phẳng đi theo camera, vẽ hai lần: đáy (`SeaFloor.shader`), rồi nước (`SeaWater.shader`). Mọi thứ đọc từ
  ảnh độ sâu (0,5 đơn vị một texel; đảo mèo 352×352, đảo chó 256×256) nằm trong file bake của từng đảo.
- **Mỗi đảo một đáy riêng.** Màn dùng đảo nào thì đáy theo đảo đó. Cảnh mở đầu lấy đáy của đúng đảo nó hiện. Ở cảnh mở đầu và đảo chó, ngoài khơi có gò và trũng tự nhiên.
- **Đáy theo ô vuông** ở Bến Cá, Tí Hon và đảo chó: mỗi ô một độ cao, như đất phía trên. Đáy là đá nâu xám, xuống thành từng thềm phẳng như bậc đất trên đảo, bờ thoải thềm rộng, bờ dốc thềm hẹp; có mỏm đá đâm ra biển, chân hải đăng đảo chó là bãi đá gồ ghề; xa quá mép ảnh độ sâu thì chìm hẳn. Ở hai đảo mèo, vách đất chỉ dựng tới mặt nước, phần dưới do đáy vẽ. Các đảo khác đáy cát thoải.
- Đáy là một màu cát đều, không vệt loang, không lưới nắng; đáy thoải có thêm đám rong. Nước có sóng dài, lấp lánh. Sát mép đất luôn có viền bọt trắng, sóng bọt chạy vào rồi rút ra; bề rộng
  tính theo khoảng cách tới bờ, không theo độ sâu.
- **Bọt theo ô vuông** ở mọi cảnh có đáy theo ô: bám đúng mép đất nổi trên mặt nước, gập vuông ở góc, mỗi ô đất một đoạn sóng thẳng, chỗ đứt quãng vỡ thành ô nhỏ bằng 1/4 ô đất. Bọt quanh tàu và quanh đá cũng vậy.
- Nước ở trận, đảo chó và cảnh mở đầu trong như nhau, và không nhận bóng của vật gì, cả mặt nước lẫn đáy.
- Vật ngập nước ngả dần sang màu nước (`GameSunk` trong `GameLit.hlsl`); trên đáy ô vuông thì giữ màu gốc, chỉ mờ dần theo độ sâu.
- Tia nắng (`SunRays.shader`) chỉ hiện ở cảnh có nắng hoặc trăng sáng. Màu nước, bọt, độ trong và tia của từng cảnh nằm trong `BattleLights`.
- Cỏ, lá, đất của đảo có tông nhiễu tự nhiên (`GameNatural`); cầu và căn cứ, nơi đánh nhau, thì không.
- Vệt rẽ nước (`ShipWake`, mockup `sea-wake.js`) nhớ đường tàu đã đi, nên cong theo tàu và tan dần.
- Sinh vật biển quanh đảo sảnh (`SeaLife`, mockup `sea-life.js`): cá con, rùa, cá chuồn, cá mập, thùng trôi. Không con nào có mặt sẵn; mỗi con từ vùng sâu trồi lên, sống theo
  tập tính của loài rồi lặn mất. Cá mập chỉ ở ngoài khơi. Zoom ra gần hết cỡ hoặc đồ họa thấp thì ẩn hết, trừ cá mập và thùng.
- Đồ họa thấp: nước một màu xanh, không nhìn thấy đáy, không bọt, không tia nắng (`GraphicsQuality`). Xem thử trên mockup đảo chó: `island.html?blocks=2&low`.

Mực biển ngập hết phần cát (`WaterY` trong `cat-island.html`, một ô dưới mặt đất; game giữ cùng số ở `CatIslandMix.SeaLevel`). Đổi mực biển thì bake lại các đảo và đảo của cảnh mở đầu.
Dưới chỗ tàu đậu luôn đủ sâu cho đáy tàu.

Đảo sảnh cũng ngập hết cát (`sea` trong `island.js`), đổi mực biển thì dựng lại (`build.py -- DogIsland`).

## Hậu kỳ

Bloom nhẹ, chỉnh màu. Máy yếu tắt bloom.

## Thứ tự làm

1. ~~Shader `Game/*`, ánh sáng thật, bóng thật, sương, quy tắc nhận bóng, ở Gallery.~~ Xong.
2. Đảo 3D thay map từng phần, mỗi phần sang `Game/*`; xoá `Battle/*` khi hết dùng.
3. Gộp mesh cho figure.
4. Nước, terrain.
5. Ngày đêm và thời tiết cho trận.
6. Hậu kỳ.
