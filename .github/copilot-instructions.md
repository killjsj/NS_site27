# Copilot Instructions

## 项目指南
- 用户指出该项目的 Init 仅在服务器启动时调用；排查重复注册时应优先调查角色切换/基础系统生命周期，而不是把 Init 重入当成原因。
- NS_site27_api 移除 Exiled 依赖时，应迁移到 LabAPI 并保留现有功能，同时允许同步修改 NS_site27_heavyThings 中依赖 API Exiled 类型的消费者，以保持解决方案可编译。当前优先迁移 NS_site27_api 和 NS_site27_heavyThings 中剩余的 Exiled 事件订阅/参数；暂不处理非事件 Exiled 包装器或自定义角色/物品基础类。- 本次迁移的当前范围是优先迁移 NS_site27_api 和 NS_site27_heavyThings 中剩余 Exiled 事件订阅/参数；暂不处理非事件 Exiled 包装器或自定义角色/物品基础类。