using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Controls;

namespace CFEmu_UI.Control_Classes
{
    public partial class RegisterView : UserControl
    {
        public class RegisterDetails : INotifyPropertyChanged
        {
            public string? RegName { get; set; }
            public int RegIndex { get; set; }
            public string? RegisterType { get; set; }

            private uint _regValue;
            public uint RegValue
            {
                get => _regValue;
                set
                {
                    if (_regValue != value)
                    {
                        _regValue = value;
                        PropertyChanged?.Invoke(
                            this,
                            new PropertyChangedEventArgs(nameof(RegValue)));
                    }
                }
            }

            public event PropertyChangedEventHandler? PropertyChanged;
        }

        public ObservableCollection<RegisterDetails> Registers { get; } = [];

        public RegisterView()
        {
            InitializeComponent();
            RegisterItems.ItemsSource = Registers;
        }

        public void SetDeviceState(CFEmu.CFTypes.DeviceState device)
        {
            Registers.Clear();

            for (int i = 0; i < 8; i++)
            {
                Registers.Add(new RegisterDetails
                {
                    RegName = $"D{i}",
                    RegIndex = i,
                    RegisterType = "D",
                    RegValue = device.D[i]
                });
            }
            for (int i = 0; i < 8; i++)
            {

                Registers.Add(new RegisterDetails
                {
                    RegName = $"A{i}",
                    RegIndex = i,
                    RegisterType = "A",
                    RegValue = device.A[i]
                });
            }
            
        }

        public void RefreshRegisters(CFEmu.CFTypes.DeviceState device)
        {
            foreach (var reg in Registers)
            {
                reg.RegValue = reg.RegisterType == "D"
                    ? device.D[reg.RegIndex]
                    : device.A[reg.RegIndex];
            }
        }
    }
}