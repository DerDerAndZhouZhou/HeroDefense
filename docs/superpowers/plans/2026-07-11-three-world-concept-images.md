# 《守桥大战》三套世界观六张效果图实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 按已确认的海岸守卫、东方幻想军阵、山海经守石洞规格生成开局/战斗共 6 张 9:16 完整效果图，并通过原尺寸与 360×640 QA。

**Architecture:** 三名主题美术各自负责一套连续场景，先生成开局图，再用开局图与对应简报作为连续性参考生成战斗图。所有图片使用 Codex 内置 `imagegen`，生成后复制到 `art_review/world_concepts/v1`；不调用 CLI、不拆透明资源、不导入 Unity。

**Tech Stack:** Codex built-in imagegen、PowerShell/System.Drawing 本地缩略与接触表、Markdown manifest。

## Global Constraints

- 每个资产单独调用一次内置 imagegen；六张图不得合并为一次生成。
- 统一 9:16、明亮高可读赛璐璐基底、顶部 HUD 安全区、底部左右单箭头点击区。
- 开局图恰好 2 条路径和 3 组 Buff 二选一；战斗图约 55% 后才分岔，左 4 障碍/HP/奖励，右两排 × 4 敌人，恰好 3 列竖直弹丸。
- 常规战斗图无 Boss、无 Buff 门、无可读文字、无商标/水印/现实军队/血腥/宗教符号。
- 候选图只进入 `H:\ydxz\art_review\world_concepts\v1`，用户批准前不进入 `engine/Assets`。

---

### Task 1: 海岸守卫连续场景

**Files:**
- Read: `art_review/world_concepts/v1/01_coast_guard_brief.md`
- Create: `art_review/world_concepts/v1/01_coast_opening_v1.png`
- Create: `art_review/world_concepts/v1/02_coast_combat_v1.png`

**Interfaces:**
- Consumes: 简报第 7.1、7.2 节完整提示词。
- Produces: 同一玩家/载具/色板下的“海岸急行”和“潮线上岸”。

- [ ] **Step 1:** 用简报 7.1 的完整提示词生成开局图；保存原始输出并记录 SHA256。
- [ ] **Step 2:** 原尺寸检查两条直线车道、三组 Buff、车辆、海岸目的地和单箭头点击区。
- [ ] **Step 3:** 以开局图作为风格连续性参考，用简报 7.2 完整提示词生成战斗图。
- [ ] **Step 4:** 检查公共海岸、双水道、上岸泡沫线、左 4 障碍、右 2×4 海洋幻想动物和 3 列弹丸。

### Task 2: 东方幻想军阵连续场景

**Files:**
- Read: `art_review/world_concepts/v1/02_army_bridge_brief.md`
- Create: `art_review/world_concepts/v1/03_army_opening_v1.png`
- Create: `art_review/world_concepts/v1/04_army_combat_v1.png`

**Interfaces:**
- Consumes: 简报第 9.1、9.2 节完整提示词。
- Produces: 同一机关弩手/关桥/甲胄色板下的“双缆部署”和“机关军阵守桥”。

- [ ] **Step 1:** 生成双缆开局图，确认恰好两根绳索、三组 Buff 和明确桥面目的地。
- [ ] **Step 2:** 生成战斗图，确认 55% 后分岔、左 4 军械障碍、右两排 × 4 原创甲兵、3 列机关弩矢。
- [ ] **Step 3:** 反向审查是否出现真实国家、历史王朝、旗帜、制服、枪械或写实战争；出现即重做。

### Task 3: 山海经守石洞连续场景

**Files:**
- Read: `art_review/world_concepts/v1/03_shanhaijing_cave_brief.md`
- Create: `art_review/world_concepts/v1/05_shanhaijing_opening_v1.png`
- Create: `art_review/world_concepts/v1/06_shanhaijing_combat_v1.png`

**Interfaces:**
- Consumes: 简报第 9、10 节完整提示词。
- Produces: 同一玩家/云翎驮兽/矿彩色板下的“断崖托降”和“洞前守卫”。

- [ ] **Step 1:** 生成开局图，确认神话动物从背后抓住背包肩带托降、两股风脉、三组 Buff 和洞前目的地。
- [ ] **Step 2:** 生成战斗图，确认洞口在玩家身后、公共岩台、55% 后分岔、左 4 封印遗物、右 2×4 异兽和 3 列岩羽弹。
- [ ] **Step 3:** 审查无符箓、八卦、神像、古画/文物复刻、恐怖墓穴或宗教仪式。

### Task 4: 团队交叉评审与交付

**Files:**
- Create: `art_review/world_concepts/v1/world_concepts_contact_sheet_v1.png`
- Create: `art_review/world_concepts/v1/world_concepts_manifest_v1.md`
- Create: `art_review/world_concepts/v1/world_concepts_review_v1.md`

**Interfaces:**
- Consumes: 六张原图和三份主题简报。
- Produces: 3×2 总览、尺寸/SHA256/提示词记录、逐图硬约束结果与返工建议。

- [ ] **Step 1:** 为六张图生成 360×640 QA 缩略图并逐项计数。
- [ ] **Step 2:** 生成 3 行 × 2 列接触表，每行对应一个世界观的开局/战斗连续性。
- [ ] **Step 3:** 三名主题负责人交叉评审不是自己负责的主题；记录硬错误与推荐顺序。
- [ ] **Step 4:** 主 Agent 原尺寸复核并保存 manifest；未通过图片只作为草稿，不进入最终接触表。

## Self-Review

- Spec coverage: 三套世界观、六张图、共同玩法不变量、连续性、缩图 QA、版权/文化风险和不导入 Unity 均有任务覆盖。
- Placeholder scan: 文件名、提示词来源、检查数量、生成方式和保存位置均已固定。
- Type consistency: 本计划只生产位图与 Markdown，不创建 Unity 类型；图片编号与三份简报一一对应。
