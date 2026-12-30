using System;
using System.IO;
using System.Text;

namespace DialEX
{
    internal static class SensorPacket
    {
        internal const string ServiceName="DialEXSensors";
        internal const string PipeName="DialEX.Sensors.v1";
        internal const int MaxFrame=65536;
        static string Limit(string name) { return name.Length>120 ? name.Substring(0,120) : name; }

        internal static byte[] Encode(ThermalFrame frame)
        {
            using(var buffer=new MemoryStream())
            using(var writer=new BinaryWriter(buffer,Encoding.UTF8))
            {
                int count=Math.Min(256,frame.Sensors.Count);
                writer.Write(count);
                for(int i=0;i<count;i++)
                {
                    var item=frame.Sensors[i];
                    writer.Write(item.Part==Thermal.Cpu);
                    writer.Write(Limit(item.Device));
                    writer.Write(Limit(item.Sensor));
                    writer.Write(item.Source=="Windows ACPI");
                    writer.Write(item.Current.Value);
                }
                if(buffer.Length>MaxFrame) throw new InvalidDataException();
                return buffer.ToArray();
            }
        }

        internal static ThermalFrame Decode(byte[] packet,bool automatic=false)
        {
            if(packet==null || packet.Length<4 || packet.Length>MaxFrame) throw new InvalidDataException();
            var frame=new ThermalFrame();
            using(var reader=new BinaryReader(new MemoryStream(packet,false),Encoding.UTF8))
            {
                int count=reader.ReadInt32();
                if(count<0 || count>256) throw new InvalidDataException();
                for(int i=0;i<count;i++)
                    frame.Add(reader.ReadBoolean()?Thermal.Cpu:Thermal.Board,Limit(reader.ReadString()),
                        Limit(reader.ReadString()),reader.ReadBoolean()?"Windows ACPI":automatic?"Dial AI EX · servizio":"LibreHardwareMonitor · admin",reader.ReadDouble());
                if(reader.BaseStream.Position!=packet.Length) throw new InvalidDataException();
            }
            return frame;
        }

    }
}
