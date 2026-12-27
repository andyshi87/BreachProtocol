# 数据有效性说明

- `潮汐监狱管道_summary.json`：`top_tokens`、样例对象名与坐标可用于主题参考；原 `mesh_blocks`、`total_mesh_verts`、`total_mesh_polys`、`top_named_by_polys` 来自偏移错误的 pass2 扫描，已移除。
- `潮汐监狱管道_objects.jsonl`：共 33,242 行，仅 `name`、`type` 与 `x/y/z` 可供名称和位置参考；`verts`、`polys` 已置为 `null`，并标记 `geometryInvalid: true`。
- 这些对象无真实面数、包围盒、UV、材质与碰撞数据，不能作为 Unity 可导入模型使用。
- 正确统计见 `../scripts/pass1_stats.json` 与 `../map_candidates.json`。
