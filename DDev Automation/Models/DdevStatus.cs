using System.Text.Json.Serialization;

namespace DDev_Automation.Models
{
    public class DdevStatus
    {
        [JsonPropertyName("status")]
        public string Status { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; }

        [JsonPropertyName("type")]
        public string Type { get; set; }

        [JsonPropertyName("approot")]
        public string AppRoot { get; set; }

        [JsonPropertyName("shortroot")]
        public string ShortRoot { get; set; }

        [JsonPropertyName("httpurl")]
        public string HttpUrl { get; set; }

        [JsonPropertyName("httpsurl")]
        public string HttpsUrl { get; set; }

        [JsonPropertyName("level")]
        public string level { get; set; }


        [JsonPropertyName("msg")]
        public string msg { get; set; }

        [JsonPropertyName("raw")]
        public DdevRaw raw { get; set; }



    }
    public class DdevRaw
    {

        [JsonPropertyName("approot")]
        public string approot { get; set; }

        [JsonPropertyName("database_type")]
        public string database_type { get; set; }

        [JsonPropertyName("database_version")]
        public string database_version { get; set; }

        [JsonPropertyName("docroot")]
        public string docroot { get; set; }

        [JsonPropertyName("hostname")]
        public string hostname { get; set; }

        [JsonPropertyName("httpsurl")]
        public string httpsurl { get; set; }

        [JsonPropertyName("name")]
        public string name { get; set; }

        [JsonPropertyName("nodejs_version")]
        public string nodejs_version { get; set; }

        [JsonPropertyName("php_version")]
        public string php_version { get; set; }

        [JsonPropertyName("primary_url")]
        public string primary_url { get; set; }


        [JsonPropertyName("status")]
        public string status { get; set; }

        [JsonPropertyName("type")]
        public string type { get; set; }

        [JsonPropertyName("urls")]
        public List<string> urls { get; set; }

        [JsonPropertyName("webserver_type")]
        public string webserver_type { get; set; }

        [JsonPropertyName("xdebug_enabled")]
        public bool xdebug_enabled { get; set; }








    }


}