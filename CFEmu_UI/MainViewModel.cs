using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using CFEmu_UI.Control_Classes;

namespace CFEmu_UI
{
    internal class MainViewModel : INotifyPropertyChanged
    {
        public ObservableCollection<RegisterView.RegisterDetails> DataRegisters { get; } = new();

        public MainViewModel()
        {
            for (int i = 0; i < 8; i++)
            {
                DataRegisters.Add(new RegisterView.RegisterDetails
                {
                    RegName = $"D{i}",
                    RegIndex = i,
                    RegisterType = "D"
                });

                DataRegisters.Add(new RegisterView.RegisterDetails
                {
                    RegName = $"A{i}",
                    RegIndex = i,
                    RegisterType = "A"
                });
            }
        }

        private CFEmu.CFTypes.DeviceState _currentDevice;
        public CFEmu.CFTypes.DeviceState CurrentDevice
        {
            get => _currentDevice;
            set
            {
                if (CurrentDevice != value)
                {
                    _currentDevice = value;
                    OnPropertyChanged();
                }
            }
        }
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string? name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
