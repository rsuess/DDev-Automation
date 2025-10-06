using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace DDev_Automation
{
    public class DdevProject : INotifyPropertyChanged
    {
        private string _status;
        private bool _hasOpenSearch;
        
        public string FolderPath { get; set; }
        public string Name { get; set; }
        public DdevConfig Config { get; set; }
        public bool IsValid => Config != null;

        public string Status
        {
            get => _status;
            set
            {
                if (_status != value)
                {
                    _status = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool HasOpenSearch
        {
            get => _hasOpenSearch;
            set
            {
                if (_hasOpenSearch != value)
                {
                    _hasOpenSearch = value;
                    OnPropertyChanged();
                }
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public override string ToString()
        {
            return $"Project: {Name} ({(IsValid ? "Valid" : "Invalid")})";
        }
    }
}