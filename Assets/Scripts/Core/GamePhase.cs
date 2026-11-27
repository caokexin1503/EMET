namespace EMET
{
    /// <summary>阶段状态机（技术总纲·主时钟与阶段状态机）。</summary>
    public enum GamePhase
    {
        Boot = 0,    // 启动界面 → 时长与内容提示屏 → 黑屏守则
        Awake = 1,   // 主角独自在书房
        Doctor = 2,  // 博士出现，开场对话，情报 1
        Voyage = 3,  // 情报 2–9
        Doubt = 4,   // 情报 10 → 疑虑对话 → 走向玻璃 → 碎裂 → 黑屏
        Field = 5,   // 加载 Field3D，由 FieldDirector 接管
        End = 6,     // 黑屏打字 mov → 回到标题
    }

    public enum DoctorMood
    {
        Gentle = 0,   // 温和
        Sermon = 1,   // 布道
        Fanatic = 2,  // 狂热
        Gloomy = 3,   // 阴沉
    }
}
