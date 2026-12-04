# 《宝可梦 冠军》对战预设与 NGC / 进化链重点物种清单

本文件用于 `NoaArkeu/pkhex-alm-collector`（`ci/auto-verify-1`）分支下的快速预设复制、批量生成实测与树莓派拉取验证，避免每次重新整理队编或重点物种清单。

---

## 一、AI 识图 / 组队输出提示词模板（复制给 Gemini）

```text
请根据我的截图或队伍需求，输出标准 Pokémon Showdown 格式的宝可梦队伍配置（多只精灵之间空一行）：
1. 只输出配置文本，不要加多余解释或 Markdown 代码块以外的废话；
2. 物种名、招式名、特性名、性格名、道具名尽量使用标准英文 Showdown 名称（若截图或需求为中文，请准确对应为标准英文名称）；
3. 若出现《宝可梦 冠军》32 制点数或 Mega 进化石，按原样写出即可（如 Champions EVs: ...）；
4. 可在单只顶部按需附加注释行（如 // Game: PK8 或 // Mode: HighestHonor）。

输出格式示例：
Dondozo (F) @ Leftovers
Ability: Unaware
Level: 100
Tera Type: Water
Champions EVs: 15 HP / 10 Atk / 0 Def / 0 SpA / 9 SpD / 32 Spe
- Protect
- Order Up
- Earthquake
- Wave Crash
```

---

## 二、《宝可梦 冠军》常用对战队伍预设（可直接整段复制导入 `/api/generate`）

### 预设 A：吃吼霸 + 米立龙 + 轰擂金刚猩 + 炽焰咆哮虎 + 耿鬼 + 仙子伊布（32 制点数）

```text
Dondozo (F) @ Leftovers
Ability: Unaware
Level: 100
Tera Type: Water
Champions EVs: 15 HP / 10 Atk / 0 Def / 0 SpA / 9 SpD / 32 Spe
- Protect
- Order Up
- Earthquake
- Wave Crash

Tatsugiri (F) @ Eviolite
Ability: Commander
Level: 100
Tera Type: Water
Champions EVs: 27 HP / 0 Atk / 1 Def / 5 SpA / 1 SpD / 32 Spe
- Muddy Water
- Dragon Pulse
- Nasty Plot
- Protect

Rillaboom (M) @ Sitrus Berry
Ability: Grassy Surge
Level: 100
Tera Type: Grass
Champions EVs: 32 HP / 1 Atk / 3 Def / 0 SpA / 30 SpD / 0 Spe
- Grassy Glide
- Protect
- Fake Out
- U-turn

Incineroar (M) @ Figy Berry
Ability: Intimidate
Level: 100
Tera Type: Ghost
Champions EVs: 32 HP / 0 Atk / 14 Def / 0 SpA / 20 SpD / 0 Spe
- Knock Off
- Parting Shot
- Flare Blitz
- Protect

Gengar (M) @ Gengarite
Ability: Cursed Body
Level: 100
Tera Type: Ghost
Champions EVs: 32 HP / 0 Atk / 1 Def / 1 SpA / 24 SpD / 8 Spe
- Shadow Ball
- Sludge Bomb
- Encore
- Protect

Sylveon (F) @ Pixie Plate
Ability: Pixilate
Level: 100
Tera Type: Fairy
Champions EVs: 22 HP / 0 Atk / 14 Def / 20 SpA / 0 SpD / 10 Spe
- Quick Attack
- Moonblast
- Hyper Voice
- Calm Mind
```

### 预设 B：经典跨代核心抽检队（班基拉斯 + 沙奈朵 + 卡比兽 + 耿鬼 Mega）

```text
Tyranitar @ Assault Vest
Ability: Sand Stream
Level: 100
Champions EVs: 32 HP / 32 Atk / 0 Def / 0 SpA / 2 SpD / 0 Spe
- Rock Slide
- Knock Off
- Low Kick
- Protect

Gardevoir @ Choice Scarf
Ability: Trace
Level: 100
Champions EVs: 4 HP / 0 Atk / 0 Def / 32 SpA / 0 SpD / 30 Spe
- Moonblast
- Psychic
- Dazzling Gleam
- Trick

Snorlax @ Leftovers
Ability: Thick Fat
Level: 100
Champions EVs: 32 HP / 24 Atk / 10 Def / 0 SpA / 0 SpD / 0 Spe
- Body Slam
- High Horsepower
- Heavy Slam
- Protect

Gengar @ Gengarite
Ability: Cursed Body
Level: 100
Tera Type: Ghost
Champions EVs: 4 HP / 0 Atk / 0 Def / 32 SpA / 0 SpD / 30 Spe
- Shadow Ball
- Sludge Bomb
- Focus Blast
- Protect
```

---

## 三、NGC / 跨代进化链重点物种清单

用于拉取树莓派最新代码后核查 **NGC（Colosseum / XD）优先路由、进化链前身回溯、地球奖章与球种/闪光规则**：

### 1. 伊布家族全系（重点回溯 `CXD` 暗之旋风）
* `Eevee`（伊布 — 非闪与闪光均需验证 `CXD` 起源、43 枚奖章与独立 `PID`/`EC`/`TID`）
* `Vaporeon`（水伊布）
* `Jolteon`（雷伊布）
* `Flareon`（火伊布）
* `Espeon`（太阳伊布）
* `Umbreon`（月亮伊布）
* `Leafeon`（叶伊布）
* `Glaceon`（冰伊布）
* `Sylveon`（仙子伊布）

### 2. 跨代 NGC 净化与进化链重点物种
* **新生代/跨代进化型回溯**：`Ursaluna`（月月熊 ← 熊宝宝）、`Kleavor`（劈斧螳螂 ← 飞天螳螂）、`Wyrdeer`（诡角鹿 ← 惊角鹿）、`Annihilape`（弃世猴 ← 火爆猴）、`Dudunsparce`（土龙节节 ← 土龙弟弟）、`Togekiss`（波克基斯 ← 波克比）
* **历代进化型与经典全勤线**：`Electivire`（电击魔兽）、`Magmortar`（鸭嘴炎兽）、`Rhyperior`（超甲狂犀）、`Tangrowth`（巨蔓藤）、`Lickilicky`（大舌舔）、`Honchkrow`（乌鸦头头）、`Mismagius`（梦妖魔）、`Ambipom`（双尾怪手）、`Yanmega`（远古巨蜓）、`Gliscor`（天蝎王）、`Probopass`（大朝北鼻）、`Roserade`（罗丝雷朵）、`Magnezone`（自爆磁怪）、`Gallade`（艾路雷朵）、`Froslass`（雪妖女）、`Mamoswine`（象牙猪）、`Dusknoir`（黑夜魔灵）、`Weavile`（玛狃拉）、`Tyranitar`（班基拉斯）、`Snorlax`（卡比兽）、`Gardevoir`（沙奈朵）

### 3. 非 NGC 远古进化补充样本
* `Farigiraf`（奇麒麟 ← 麒麟奇）
* `Kingambit`（仆斩将军 ← 劈斩司令）

---

## 四、树莓派拉取与验证命令

在树莓派 `/home/pi/pkhex-alm-collector` 切换并拉取 `ci/auto-verify-1`，重建容器后运行批量审计（将 `<PI_HOST>` 替换为你的树莓派地址，例如 `192.168.0.164`）：

```bash
cd /home/pi/pkhex-alm-collector
git checkout ci/auto-verify-1
git pull origin ci/auto-verify-1
docker compose up -d --build
curl -s http://<PI_HOST>:8080/api/selftest
curl -s -X POST http://<PI_HOST>:8080/api/audit
```
