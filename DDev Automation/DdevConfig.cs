using System;
using System.Collections.Generic;
using System.IO;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace DDev_Automation
{
    public class Database
    {
        public string type { get; set; }
        public string version { get; set; }
    }

    public class DdevConfig
    {
        public string name { get; set; }
        public string type { get; set; }
        public string docroot { get; set; }
        public string php_version { get; set; }
        public string webserver_type { get; set; }
        public string router_http_port { get; set; }
        public string router_https_port { get; set; }
        public string xdebug_enabled { get; set; }
        public List<string> additional_hostnames { get; set; } = new();
        public List<string> additional_fqdns { get; set; } = new();
        public Database database { get; set; }
        public List<string> upload_dirs { get; set; } = new();
        public string use_dns_when_possible { get; set; }
        public string composer_version { get; set; }
        public string disable_settings_management { get; set; }
        public List<string> web_environment { get; set; } = new();
        public string corepack_enable { get; set; }

        public static DdevConfig LoadFromFile(string configPath)
        {
            if (!File.Exists(configPath))
                return null;

            try
            {
                // Read the file content and ensure proper line endings
                var yamlContent = File.ReadAllText(configPath)
                    .Replace("\r\n", "\n")
                    .Replace("\r", "\n");

                // Debug output
                System.Diagnostics.Debug.WriteLine($"Attempting to parse YAML from {configPath}:");
                System.Diagnostics.Debug.WriteLine(yamlContent);

                var deserializer = new DeserializerBuilder()
                    .WithNamingConvention(UnderscoredNamingConvention.Instance)
                    .IgnoreUnmatchedProperties()
                    .Build();

                try
                {
                    var config = deserializer.Deserialize<DdevConfig>(yamlContent);
                    
                    if (config == null)
                    {
                        System.Diagnostics.Debug.WriteLine("Deserialization returned null");
                        return null;
                    }

                    // Initialize any null collections
                    config.additional_hostnames ??= new List<string>();
                    config.additional_fqdns ??= new List<string>();
                    config.upload_dirs ??= new List<string>();
                    config.web_environment ??= new List<string>();

                    return config;
                }
                catch (YamlException yamlEx)
                {
                    System.Diagnostics.Debug.WriteLine($"YAML parsing error: {yamlEx.Message}");
                    System.Diagnostics.Debug.WriteLine($"Start: {yamlEx.Start}, End: {yamlEx.End}");
                    return null;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading config: {ex.Message}");
                System.Diagnostics.Debug.WriteLine(ex.StackTrace);
                return null;
            }
        }

        public override string ToString()
        {
            return $"DDEV Config: {name} ({type})";
        }
    }
}