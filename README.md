# MusicBee LDDC

中文 | [English](./README_en.md)

一个适用于 MusicBee 的桌面歌词插件，作为 [LDDC](https://github.com/chenmozhijin/LDDC) 主程序的客户端（需搭配 [LDDC](https://github.com/chenmozhijin/LDDC) 使用）

## 安装

1. 从 [Releases](https://github.com/chenmozhijin/foo_lddc/releases) 下载最新的 `mb_lddc.dll`
2. 将 `mb_lddc.dll` 复制到 MusicBee 的插件目录（通常是 `MusicBee 安装目录\Plugins`）
3. 重启 MusicBee
4. 在 MusicBee 的 编辑 > 首选项 > 插件 中启用 mb\_lddc 插件 (通常默认启用）

## 使用方法

1. 确保已经下载并至少运行一次 LDDC 主程序（v0.7.0 以上版本）
2. 启动 MusicBee，mb\_lddc 插件会自动连接到 LDDC 服务
3. 播放音乐时，歌词会自动显示在桌面上（无需使用其他插件下载歌词）

## 通信协议

插件通过本地 TCP 连接与 LDDC 主程序通信：

- **插件 → LDDC**: 发送播放状态、歌曲信息
- **LDDC → 插件**: 发送播放控制命令

### 消息类型

#### 插件发送到 LDDC

- `new_desktop_lyrics_instance` - 注册新实例
- `start` - 播放开始
- `chang_music` - 歌曲切换
- `stop` - 播放停止
- `pause`/`proceed` - 暂停/继续
- `sync` - 进度同步

#### LDDC 发送到插件

- `play` - 播放
- `pause` - 暂停
- `stop` - 停止
- `prev` - 上一首
- `next` - 下一首

## 注意事项

1. 本插件需要配合 [LDDC](https://github.com/chenmozhijin/LDDC) 使用，请先下载并至少运行一次 LDDC 主程序
2. 如果你移动了 LDDC 主程序，请在移动后至少运行一次 LDDC 主程序
3. 插件会自动从 `%LOCALAPPDATA%\LDDC\info.json` 读取 LDDC 配置信息

## 技术架构

mb\_lddc 参考了 [foo\_lddc](https://github.com/chenmozhijin/foo_lddc) 的设计，采用相同的通信协议：

- **JsonHelper.cs** - JSON 序列化和反序列化
- **LddcClient.cs** - LDDC 通信核心（TCP 连接、消息处理）
- **LDDC.cs** - MusicBee 插件主逻辑（事件监听、回调处理）
- **MusicBeeInterface.cs** - MusicBee API 接口定义

## 致谢

- 感谢 [chenmozhijin](https://github.com/chenmozhijin) 开发的 LDDC 项目和 foo\_lddc 插件
- 本插件基于 foo\_lddc ，由AI实现

## 许可证

MIT
