using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DDev_Automation.Models
{
    public class ProjectInfo
    {
        public string Folder { get; set; }
        public string ProjectName { get; set; }
        public string ProjectType { get; set; }
        public string PhpVersion { get; set; }
        public string DatabaseType { get; set; }
        public string DatabaseVersion { get; set; }
        public string ComposerVersion { get; set; }
        public string Status { get; set; } // For coloring

        public ProjectInfo()
        {
            // Initialize empty strings to prevent null reference exceptions
            Folder = string.Empty;
            ProjectName = string.Empty;
            ProjectType = string.Empty;
            PhpVersion = string.Empty;
            DatabaseType = string.Empty;
            DatabaseVersion = string.Empty;
            ComposerVersion = string.Empty;
            Status = string.Empty;
        }

        public override string ToString()
        {
            return $"{ProjectName} ({ProjectType})";
        }
    }
}
