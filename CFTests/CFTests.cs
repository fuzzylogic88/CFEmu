
using System.Text;
using static CFEmu.CFTypes;

namespace CFEmu
{
    [TestClass]
    public sealed class CFTests
    {
        [TestClass]
        public class CPUTests
        {
            /// <summary>
            /// Test RAM r/w functionality
            /// </summary>
            [TestMethod]
            public void RamRW()
            {
                DeviceState ds = new(new byte[0], new byte[0], false);

                // write long
                ds.RamWrite(0, 0xFEDCBA98, Size.Long);

                // get byte, word, long, from long
                Assert.AreEqual((uint)0x00000098, ds.RamRead(0, Size.Byte));
                Assert.AreEqual((uint)0x0000BA98, ds.RamRead(0, Size.Word));
                Assert.AreEqual(0xFEDCBA98, ds.RamRead(0, Size.Long));



                // write byte get byte
                ds.RamWrite(128, 0xFEDCBA98, Size.Byte);
                Assert.AreEqual((uint)0x00000098, ds.RamRead(128, Size.Long));
                Assert.AreEqual((uint)0x00000098, ds.RamRead(128, Size.Byte));

                // write word get word
                ds.RamWrite(256, 0xFEDCBA98, Size.Word);
                Assert.AreEqual((uint)0x0000BA98, ds.RamRead(256, Size.Long));
                Assert.AreEqual((uint)0x0000BA98, ds.RamRead(256, Size.Word));

                // write long get long
                ds.RamWrite(512, 0xFEDCBA98, Size.Long);
                Assert.AreEqual(0xFEDCBA98, ds.RamRead(512, Size.Long));



                // write byte to preexisting, get new long
                ds.RamWrite(512, 0xEE, Size.Byte);
                Assert.AreEqual(0xFEDCBAEE, ds.RamRead(512, Size.Long));

                // write word to preexisting, get new long
                ds.RamWrite(512, 0xEEEE, Size.Word);
                Assert.AreEqual(0xFEDCEEEE, ds.RamRead(512, Size.Long));

                // write long to preexisting, get new long
                ds.RamWrite(512, 0xEEEEEEEE, Size.Long);
                Assert.AreEqual(0xEEEEEEEE, ds.RamRead(512, Size.Long));

            }
        }

        [TestClass]
        public class InstructionTests
        {
            [TestMethod]
            public void TestHalt()
            {
                // pad to 64 bits for opc/extA/extB read during decode
                DeviceState ds = new(Encoding.UTF8.GetBytes("4AC8000000000000"), new byte[0], false);
                ds.Reset(pc: 0, setCREG: false);

                CFMain.DecodeAndExecuteAtPC(ds);
                Assert.IsTrue(ds.CPU_HALT);
            }
        }
    }
}
