namespace CFEmu
{
    public static class CFTypes
    {
        public class DeviceState
        {
            public DeviceState Clone()
            {
                DeviceState copy = (DeviceState)MemberwiseClone();

                //copy.RAM = (uint[])RAM.Clone();
                copy.D = (uint[])D.Clone();
                copy.A = (uint[])A.Clone();

                return copy;
            }

            public DeviceState(byte[] progRom, byte[] suppRom, bool stepInstruction)
            {

            step_instruction = stepInstruction;
                prog_rom = progRom;
                supp_rom = suppRom;

                /*
                // 4MB program ROM
                if (!string.IsNullOrEmpty(progRom))
                {
                    if (File.Exists(progRom))
                    {
                        prog_rom = File.ReadAllBytes(progRom);
                    }
                    else
                    {
                        prog_rom = Convert.FromHexString(progRom);
                    }
                }
                else
                {
                    Console.WriteLine("[!] No program data loaded.");
                }

                // 8Kbit / 1Kbyte external EEPROM)
                if (!string.IsNullOrEmpty(suppRom))
                {
                    if (File.Exists(suppRom))
                    {
                        supp_rom = File.ReadAllBytes(suppRom);
                    }
                    else
                    {
                        supp_rom = Convert.FromHexString(suppRom);
                    }
                }
                else
                {
                    Console.WriteLine("[!] No supplimentary ROM data loaded.");
                }
                */
            }

            private bool step_instruction;
            public bool CPU_HALT = false;

            public int user_stack_ptr = 0;
            public int interrupt_mask = 0;
            public uint PC = 0;

            // 16bit sreg 0-7: user byte, 8-15: system byte
            public ushort SREG = 0b00000000_00000000;

            // GPR D7-D0, A7-A0 (section 1-2)
            public uint[] D = new uint[8]; // D0-D7
            public uint[] A = new uint[8]; // A0-A7, where A7 is stack pointer

            public Dictionary<ushort, uint> ControlRegisters = new()
            {
                [0x000] = 0x00000000, // SFC
                [0x001] = 0x00000000, // DFC
                [0x800] = 0x00000000, // USP
                [0x801] = 0x00000000, // VBR
                [0x002] = 0x00000000, // CACR
                [0x004] = 0x00000000, // ACR0 
                [0x005] = 0x00000000, // ACR1 
                [0xC04] = 0x00000000, // RAMBAR 
                [0x802] = 0x00000000, // CAAR
                [0x803] = 0x00000000, // MSP
                [0x804] = 0x00000000, // ISP
            };

            public static int RAM_SIZE = 0x2FFFFFF; // 2x 512K x 16Bit x 2 bank chips
            private uint[] RAM = new uint[RAM_SIZE];

            public uint perihph_base = 0x01FFE000;
            public uint perihph_end = 0x01FFFFFF;

            public readonly byte[] prog_rom;
            public readonly byte[] supp_rom;

            public uint RamRead(uint addr, Size sz)
            {
                // eventually break out periph. by address space and handle differently
                if (addr >= perihph_base && addr <= perihph_end)
                {
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine($"MMIO R.{sz}: 0x{addr:X8} -> 0x{RAM[addr]:X8}");
                    Console.ForegroundColor = ConsoleColor.White;
                }
                else
                {
                    Console.WriteLine($"RAM R.{sz}: 0x{addr:X8} -> 0x{RAM[addr]:X8}");
                }

                return sz switch
                {
                    Size.Byte => RAM[addr] & 0xFF,
                    Size.Word => RAM[addr] & 0xFFFF,
                    Size.Long => RAM[addr],
                    _ => throw new Exception("No size provided to RamRead()"),
                };
            }

            public void RamWrite(uint addr, uint data, Size sz)
            {
                if (addr >= perihph_base && addr <= perihph_end)
                {
                    // write to peripheral
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine($"MMIO W.{sz}: 0x{addr:X8} <- 0x{data:X8}");
                    Console.ForegroundColor = ConsoleColor.White;
                }
                else
                {
                    Console.WriteLine($"RAM W.{sz}: 0x{addr:X8} <- 0x{data:X8}");
                }

                RAM[addr] = sz switch
                {
                    Size.Byte => (RAM[addr] & 0xFFFFFF00) | (data & 0xFF),
                    Size.Word => (RAM[addr] & 0xFFFF0000) | (data & 0xFFFF),
                    Size.Long => data,
                    _ => throw new Exception("No size provided to RamWrite()"),
                };
            }

            // Reset Exception : Section 8-6
            public void Reset(ushort? sreg = 0x2000, bool setCREG = true, uint? pc = 0x400)
            {
                if (sreg.HasValue)
                {
                    SREG = sreg.Value;                  // default: set supervisor mode (S=1, M=0)
                }                       

                interrupt_mask = 0x7;                   // interrupt priority level $7 (111)

                if (setCREG)
                {
                    ControlRegisters[0x804] =
                        (uint)prog_rom[0x0] << 24 |
                        (uint)prog_rom[0x1] << 16 |
                        (uint)prog_rom[0x2] << 8 |
                        prog_rom[0x3];
                }

                if (pc.HasValue)
                {
                    PC = pc.Value;
                }

                // prefetch three words? // 
                Console.WriteLine($"CPU reset: PC: 0x{PC:X8}, SREG: 0x{sreg:X8}, setCREG:{setCREG}, Int msk: 0x{interrupt_mask:X4}");
            }

            private readonly int clockDelayMs = 0;
            static bool clock_enabled = false;
            public ManualResetEvent clockTick = new(false);

            /// <summary>
            /// Generates a periodic timer pulse
            /// </summary>
            private void clock_task()
            {
                while (true)
                {
                    while (clock_enabled)
                    {
                        if (step_instruction)
                        {
                            Console.ReadKey();
                        }
                        else
                        {
                            Thread.Sleep(clockDelayMs);
                        }
                        clockTick.Set();
                    }
                }
            }
            public void EnableClock()
            {
                if (!clock_enabled)
                {
                    clock_enabled = true;
                    Task.Factory.StartNew(clock_task);
                    Console.WriteLine("Clock enabled.");
                }
                else
                {
                    Console.WriteLine("Clock already enabled.");
                }
            }
            public void DisableClock()
            {
                clock_enabled = false;
                Console.WriteLine("Clock disabled.");
            }
            public void WaitTick()
            {
                clockTick.WaitOne();
                clockTick.Reset();
            }
        }

        public enum QMathOp
        {
            ADD,        // addq
            SUBRACT,    // subq
        }

        public enum QMoveOp
        {
            MOVEQ,      // move quick
            MOVE3Q      // move 3-bit data quick
        }

        public enum Size
        {
            /// <summary>
            /// 8-bit value
            /// </summary>
            Byte,
            
            /// <summary>
            /// 16-bit value
            /// </summary>
            Word,

            /// <summary>
            /// 32-bit value
            /// </summary>
            Long,

            /// <summary>
            /// A default value, used for peripheral memory changes
            /// </summary>
            Unknown
        }

        public enum BranchConditions : ushort
        {
            CarryClear = 0b0100,
            CarrySet = 0b0101,
            Equal = 0b0111,
            GreaterOrEqual = 0b1100,
            GreaterThan = 0b1110,
            High = 0b0010,
            LessOrEqual = 0b1111,
            LowerOrSame = 0b0011,
            LessThan = 0b1101,
            Minus = 0b1011,
            NotEqual = 0b0110,
            Plus = 0b1010,
            OverflowClear = 0b1000,
            OverflowSet = 0b1001,
            Unknown
        }

        public enum AddressingMode
        {
            DataRegisterDirect,                                             //0b000
            AddressRegisterDirect,                                          //0b001
            AddressRegisterIndirect,                                        //0b010
            AddressRegisterIndirectWithPostIncrement,                       //0b011
            AddressRegisterIndirectWithPreDecrement,                        //0b100
            AddressRegisterIndirectWithDisplacement,                        //0b101
            AddressRegisterIndirectWithScaledIndexAnd8bitDisplacement,      //0b110
            ProgramCounterIndirectWithDisplacement,                         //0b111
            ProgramCounterIndirectWithScaledIndexAnd8bitDisplacement,       //0b111
            AbsoluteShortData,                                              //0b111
            AbsoluteLongData,                                               //0b111
            ImmediateData,                                                  //0b111
            Unknown                                                         //0b1111
        }
    }
}
