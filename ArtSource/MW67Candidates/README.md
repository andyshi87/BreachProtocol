# MW67 素材审计与 P1 取用说明

本目录保存 3 个子任务对 `D:\图形资产\MW67` 的盘点结果。源目录未做任何修改，报告中的路径、体积和预览图均来自本地读取。

## 1. 三类素材的结论

| 子目录 | 报告入口 | 结论 | 是否进入 `Assets/` |
|---|---|---|---|
| `Maps/` | `report_maps.md`、`map_candidates.json` | 6 个 `.blend` 共 54.66 GB，最大单个 15.78 GB，本机 16 GB 内存无法直接打开，未导出地图 FBX。只把拓扑骨架思路（十字交叉火力、双巷货运、环形管廊、L 型枢纽、下沉沟槽、偏置高台）吸收进 P1 关卡设计 | 否 |
| `CharsProps/` | `report_chars_props.md`、`char_candidates.json` | 导出了小刀、216 头盔、面罩、护板 4 个 FBX 及配套贴图到 `CharsProps/exported/`。小兵与 Boss 模型只有盘点数据，没有内置动画，直接接入需要重做骨骼映射 | 否 |
| `TexturesDocs/` | `report_textures_docs.md`、`texture_backdrop_manifest.json` | `stage_backdrops/` 里的 12 张卫星攻略图带红圈、绿色点位字和白框小图，与游戏内场景画风不一致；素材库内没有环境 PBR 贴图，987 张图片全是角色和装备贴图 | 否 |

## 2. 版权与发行边界

角色、头盔、面罩、护板与地图 `.blend` 属于《三角洲行动》（DeltaForce）提取资产，版权归原权利人。`CharsProps/exported/` 和 `Maps/` 只供本地造型比例研究，不能拷入 `Assets/`、不能打进 Windows 构建包，也不能用于对外发行。`Backups/`、`Builds/` 与打包脚本若做全目录拷贝，也需排除 `ArtSource/MW67Candidates/`。

## 3. P1 实际采用的替代方案

1. 场地几何，14 套独立骨架全部在项目内由 `ArenaBuilder.Skeletons.cs` 代码生成，只借拓扑思路，不借源模型。
2. 工业构件，用 Blender 4.5 自建 4 个低模 FBX，生成脚本在 `Tools/blender/build_skeleton_props.py`：
   - `skeleton_pump_valve.fbx`，泵组掩体（带阀轮、压力表、警示条），约 1536 三角面。
   - `skeleton_cargo_pallet.fbx`，双层捆扎货箱组，约 864 三角面。
   - `skeleton_catwalk_arch.fbx`，净跨 4.6m 的龙门拱架，约 1188 三角面。
   - `skeleton_coolant_tank.fbx`，三道箍环立式冷却罐，约 1512 三角面。
3. 选关背景图，第 2～15 关使用 Agnes（`agnes-image-2.5-flash`）按各骨架几何提示词生成的专属场景图，清单在 `Tools/art/agnes_prompts_pass11_scenes.json`，原图与接口记录归档在 `ArtSource/AgnesPass11Scenes/`，最终规格为 2048×1152。
