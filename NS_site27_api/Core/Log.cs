using LabApi.Features.Console;

namespace NS_site27_api
{
    public static class Log
    {
        public static void Debug(object message)
        {
            Logger.Debug(message, Plugin.Instance?.Config.Debug == true);
        }

        public static void Info(object message)
        {
            Logger.Info(message);
        }

        public static void Warn(object message)
        {
            Logger.Warn(message);
        }

        public static void Error(object message)
        {
            Logger.Error(message);
        }
    }
}
