using System.Configuration;

namespace LMS
{
    /// <summary>
    /// The one place the database connection comes from.
    /// Change the server name in App.config (the "LibraryDB" connection string) - nowhere else.
    /// </summary>
    internal static class Db
    {
        public static string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["LibraryDB"].ConnectionString; }
        }
    }
}
