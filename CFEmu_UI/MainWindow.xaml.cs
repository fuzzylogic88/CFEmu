using CFEmu;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace CFEmu_UI
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private MainViewModel _mainViewModel { get; set; } = new();
        private TextWriter originalOutput;

        private LinkedList<CFTypes.DeviceState> _timeTravelBuffer = new();
        private const int _maxBuffLen = 64;

        private readonly SemaphoreSlim _StepSem = new(0);

        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainViewModel();

            originalOutput = Console.Out;
            Console.SetOut(new RichTextBoxWriter(ConsoleOutput));

            ConsoleOutput.Document.PagePadding = new Thickness(0);
            ConsoleOutput.Document.Blocks.Clear();

            ConsoleOutput.Document.Blocks.Add(
                new Paragraph
                {
                    Margin = new Thickness(0),
                    LineHeight = 15
                }
            );
        }
        protected override void OnClosed(EventArgs e)
        {
            Console.SetOut(originalOutput);
            base.OnClosed(e);
        }
        private class RichTextBoxWriter : TextWriter
        {
            private readonly RichTextBox output;

            public RichTextBoxWriter(RichTextBox output)
            {
                this.output = output;
            }

            public override System.Text.Encoding Encoding => System.Text.Encoding.UTF8;

            public override void Write(string? value)
            {
                if (value == null) return;

                output.Dispatcher.BeginInvoke(() =>
                {
                    output.AppendText(value);
                    output.ScrollToEnd();
                });
            }

            public override void WriteLine(string? value)
            {
                Write(value + Environment.NewLine);
            }
        }
        private async void SetupButton_Click(object sender, RoutedEventArgs e)
        {
            // Begin executing
            await StartProgram();
        }

        CancellationToken _ct;
        private async Task StartProgram()
        {
            stepEn = false;

            // set up device state and load ROM
            byte[] progRom = File.ReadAllBytes("prog_rom.bin");
            byte[] suppRom = File.ReadAllBytes("supp_rom.bin");

            CFTypes.DeviceState ds = new(progRom, suppRom, true);
            _timeTravelBuffer.AddLast(ds);

            // Set up UI for new device
            _mainViewModel.CurrentDevice = ds;
            DataRegisterView.SetDeviceState(_mainViewModel.CurrentDevice);

            _mainViewModel.CurrentDevice.Reset();
            _mainViewModel.CurrentDevice.EnableClock();
            while (!_mainViewModel.CurrentDevice.CPU_HALT)
            {
                if (stepEn)
                {
                    await _StepSem.WaitAsync(_ct);
                }

                if (_mainViewModel.CurrentDevice.PC == 0x4C6)
                {
                    Console.WriteLine("break!");
                    stepEn = true;
                }

                CFMain.ApplyPeriphState(_mainViewModel.CurrentDevice);
                CFMain.DecodeAndExecuteAtPC(_mainViewModel.CurrentDevice);
                DataRegisterView.RefreshRegisters(_mainViewModel.CurrentDevice);

 
                _timeTravelBuffer.AddLast(_mainViewModel.CurrentDevice.Clone());
                if (_timeTravelBuffer.Count >= _maxBuffLen)
                {
                    _timeTravelBuffer.RemoveFirst();
                }
            }
        }
        private bool stepEn = false;

        private void HaltButton_Click(object sender, RoutedEventArgs e)
        {
            _mainViewModel.CurrentDevice.CPU_HALT = true;
            _StepSem.Release();
        }

        private void StepInstructionButton_Click(object sender, RoutedEventArgs e)
        {
            _StepSem.Release();
        }

        private void PrevInstructionButton_Click(object sender, RoutedEventArgs e)
        {
            // overwrite current device state with previous in Queue
            if (_timeTravelBuffer.LastOrDefault() != null)
            {
                _mainViewModel.CurrentDevice = _timeTravelBuffer.Last!.Value;
                _timeTravelBuffer.RemoveLast();

                Console.WriteLine($"<-- Moved back to PC 0x{_mainViewModel.CurrentDevice.PC:X8}!");
            }
            else
            {
                Console.WriteLine("No remaining states in list to restore!");
            }
        }

        private void MemWriteButton_Click(object sender, RoutedEventArgs e)
        {
            if (_mainViewModel.CurrentDevice != null)
            {

                string addr = memWriteAddrTextBox.Text.Trim();
                string value = memWriteValueTextBox.Text.Trim();

                if (addr.Length == 8 && uint.TryParse(addr, System.Globalization.NumberStyles.HexNumber, null, out uint address))
                {
                    if (value.Length == 8 && uint.TryParse(value, System.Globalization.NumberStyles.HexNumber, null, out uint ramValue))
                    {
                        _mainViewModel.CurrentDevice.RamWrite(address, ramValue, CFTypes.Size.Long);
                        Console.WriteLine($"Memory[0x{address:X8}] set to 0x{ramValue:X8}");
                    }
                }
                else
                {
                    Console.WriteLine("Invalid input! Please enter an 8-digit hexadecimal number.");
                }
            }
        }
    }
}