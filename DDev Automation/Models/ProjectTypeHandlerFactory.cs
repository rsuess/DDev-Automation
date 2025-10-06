using System;

namespace DDev_Automation.Models
{
    public class ProjectTypeHandlerFactory
    {
        public static ProjectTypeHandler GetHandler(string projectType)
        {
            return projectType.ToLower() switch
            {
                "magento" or "magento2" => new MagentoHandler(),
                //"wordpress" => new WordPressHandler(),
                //"drupal" or "drupal6" or "drupal7" => new DrupalHandler(),
                //"laravel" => new LaravelHandler(),
                //"php" => new PhpHandler(),
                //"python" => new PythonHandler(),
                _ => new GenericHandler()
            };
        }
    }

    // Stub handlers for other project types
    //public class WordPressHandler : ProjectTypeHandler
    //{
    //    public override async Task CreateNew(string projectType, string projectDirectory, string projectName, string phpVersion, string webserverType, string additionalFqdns, string databaseType, string databaseVersion, string composerVersion, bool enableVarnish, bool enableRabbitMq, string docroot)
    //    {
    //        throw new NotImplementedException("WordPress project creation not yet implemented");
    //    }
    //}

    //public class DrupalHandler : ProjectTypeHandler
    //{
    //    public override async Task CreateNew(string projectType, string projectDirectory, string projectName, string phpVersion, string webserverType, string additionalFqdns, string databaseType, string databaseVersion, string composerVersion, bool enableVarnish, bool enableRabbitMq, string docroot)
    //    {
    //        throw new NotImplementedException("Drupal project creation not yet implemented");
    //    }
    //}

    //public class LaravelHandler : ProjectTypeHandler
    //{
    //    public override async Task CreateNew(string projectType, string projectDirectory, string projectName, string phpVersion, string webserverType, string additionalFqdns, string databaseType, string databaseVersion, string composerVersion, bool enableVarnish, bool enableRabbitMq, string docroot)
    //    {
    //        throw new NotImplementedException("Laravel project creation not yet implemented");
    //    }
    //}

    //public class PhpHandler : ProjectTypeHandler
    //{
    //    public override async Task CreateNew(string projectType, string projectDirectory, string projectName, string phpVersion, string webserverType, string additionalFqdns, string databaseType, string databaseVersion, string composerVersion, bool enableVarnish, bool enableRabbitMq, string docroot)
    //    {
    //        throw new NotImplementedException("PHP project creation not yet implemented");
    //    }
    //}

    //public class PythonHandler : ProjectTypeHandler
    //{
    //    public override async Task CreateNew(string projectType, string projectDirectory, string projectName, string phpVersion, string webserverType, string additionalFqdns, string databaseType, string databaseVersion, string composerVersion, bool enableVarnish, bool enableRabbitMq, string docroot)
    //    {
    //        throw new NotImplementedException("Python project creation not yet implemented");
    //    }
    //}

    public class GenericHandler : ProjectTypeHandler
    {
        public override async Task CreateNew(string projectType, string projectDirectory, string projectName, string phpVersion, string webserverType, string additionalFqdns, string databaseType, string databaseVersion, string composerVersion, bool enableVarnish, bool enableRabbitMq, bool enableOpenSearch, string docroot)
        {
            throw new NotImplementedException($"Project type '{projectType}' creation not yet implemented");
        }
    }
}