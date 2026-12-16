using System.ComponentModel;

namespace Kipia
{
    // Одна строка заявки (один экземпляр прибора)
    public class RequestLine
    {
        public int InstanceId { get; set; }      // Код_экземпляра
        public string DeviceText { get; set; }   // Модель + исполнение
        public string SerialNumber { get; set; } // Заводской номер
        public string InstallPlace { get; set; } // Место установки
        public string ObjectAddress { get; set; }// Адрес объекта
    }

    // Состояние программы
    public static class Session
    {
        public static int UserId { get; set; } = 0;
        public static string FullName { get; set; } = "";
        public static string Role { get; set; } = "";

        public static bool LoggedOut { get; set; } = false;
        public static BindingList<RequestLine> RequestLines { get; set; } = new BindingList<RequestLine>();

        public static bool IsAuth => UserId > 0;
        public static bool IsAdmin => Role == "Администратор";
        public static bool IsStaff => IsAdmin || Role == "Менеджер";

        public static void Clear()
        {
            UserId = 0;
            FullName = "";
            Role = "";
            RequestLines.Clear();
        }
    }
}