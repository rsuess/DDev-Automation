using System.Threading.Tasks;

namespace DDev_Automation.Models
{
    public abstract class ProjectTypeHandler
    {
        public abstract Task CreateNew(
            string projectType,
            string projectDirectory,
            string projectName,
            string phpVersion,
            string webserverType,
            string additionalFqdns,
            string databaseType,
            string databaseVersion,
            string composerVersion,
            bool enableVarnish,
            bool enableRabbitMq,
            bool enableOpenSearch,
            string docroot
           
        );

        protected static string SanitizeFolderName(string folderName)
        {
            // Replace spaces with underscores and remove invalid characters
            return string.Join("_", folderName.Split(System.IO.Path.GetInvalidFileNameChars()));
        }
    }
}