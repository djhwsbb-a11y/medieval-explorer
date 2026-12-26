using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Medieval
{
    // Only the selected adapter is bound. No DNS, discovery, forwarding, relays or auto-join.
    internal readonly struct LanAdapter
    {
        internal readonly IPAddress Address;
        readonly uint mask, ip;
        internal LanAdapter(IPAddress address, IPAddress subnetMask)
        {
            Address = address;
            ip = Number(address);
            mask = Number(subnetMask);
        }
        static uint Number(IPAddress address)
        {
            byte[] a = address.GetAddressBytes();
            return ((uint)a[0] << 24) | ((uint)a[1] << 16) | ((uint)a[2] << 8) | a[3];
        }
        static bool Private(IPAddress address)
        {
            if (address == null || address.AddressFamily != AddressFamily.InterNetwork) return false;
            uint a = Number(address);
            return (a >> 24) == 10 || (a >> 20) == 0xAC1 || (a >> 16) == 0xC0A8;
        }
        internal bool Accepts(IPAddress other)
        {
            if (Address.Equals(IPAddress.Loopback)) return other.Equals(IPAddress.Loopback);
            if (!Private(other) || !Private(Address) || mask == 0) return false;
            uint n = Number(other);
            return n != ip && (n & mask) == (ip & mask) && (n & ~mask) != 0 && (n | mask) != uint.MaxValue;
        }
        internal bool Parse(string entered, out IPAddress address)
        {
            string s = (entered ?? "").Trim();
            return IPAddress.TryParse(s, out address) && address.ToString() == s && Accepts(address);
        }
        internal static List<LanAdapter> Available()
        {
            var result = new List<LanAdapter>();
            foreach (NetworkInterface network in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (network.OperationalStatus != OperationalStatus.Up) continue;
                switch (network.NetworkInterfaceType)
                {
                    case NetworkInterfaceType.Ethernet:
                    case NetworkInterfaceType.GigabitEthernet:
                    case NetworkInterfaceType.FastEthernetFx:
                    case NetworkInterfaceType.FastEthernetT:
                    case NetworkInterfaceType.Wireless80211: break;
                    default: continue;
                }
                foreach (var endpoint in network.GetIPProperties().UnicastAddresses)
                {
                    if (!Private(endpoint.Address) || endpoint.IPv4Mask == null || Number(endpoint.IPv4Mask) == 0) continue;
                    result.Add(new LanAdapter(endpoint.Address, endpoint.IPv4Mask));
                }
            }
            return result;
        }
    }

    // Coordinates and animation parameters only. No strings, paths, input events, save data or commands.
    internal struct LanFrame
    {
        internal float X, Y, Z, Yaw, Vx, Vy, Vz;
        internal byte Flags, Outfit, Weapon, ShieldMode, ShieldModel, Face, Hair, HairColor, Beard, Skin, Build, Tall;
        internal byte Mode, Clip, Attack, Roll, Block, Aim, Death, Draw, Pitch, LookYaw, Flinch, Mount;
        internal bool Valid =>
            Math.Abs(X) <= 3072 && Math.Abs(Z) <= 3072 && Y >= -128 && Y <= 4096 &&
            Yaw >= 0 && Yaw <= 360 && Math.Abs(Vx) <= 160 && Math.Abs(Vz) <= 160 && Math.Abs(Vy) <= 240 &&
            Outfit < 12 && Weapon < 18 && ShieldMode <= 2 && ShieldModel <= 5 && Face < 5 &&
            Hair < Gear.Hairs.Length && HairColor < 8 && Beard < 6 && Skin < 6 && Mode <= 3 && Clip <= 32 &&
            Mount <= 3 && (Mode == 3) == (Mount != 0);

        internal void Write(BinaryWriter w)
        {
            w.Write(X); w.Write(Y); w.Write(Z); w.Write(Yaw); w.Write(Vx); w.Write(Vy); w.Write(Vz);
            w.Write(Flags); w.Write(Outfit); w.Write(Weapon); w.Write(ShieldMode); w.Write(ShieldModel);
            w.Write(Face); w.Write(Hair); w.Write(HairColor); w.Write(Beard); w.Write(Skin); w.Write(Build); w.Write(Tall);
            w.Write(Mode); w.Write(Clip); w.Write(Attack); w.Write(Roll); w.Write(Block); w.Write(Aim);
            w.Write(Death); w.Write(Draw); w.Write(Pitch); w.Write(LookYaw); w.Write(Flinch); w.Write(Mount);
        }
        internal void Read(BinaryReader r)
        {
            X = r.ReadSingle(); Y = r.ReadSingle(); Z = r.ReadSingle(); Yaw = r.ReadSingle();
            Vx = r.ReadSingle(); Vy = r.ReadSingle(); Vz = r.ReadSingle();
            Flags = r.ReadByte(); Outfit = r.ReadByte(); Weapon = r.ReadByte();
            ShieldMode = r.ReadByte(); ShieldModel = r.ReadByte();
            Face = r.ReadByte(); Hair = r.ReadByte(); HairColor = r.ReadByte(); Beard = r.ReadByte();
            Skin = r.ReadByte(); Build = r.ReadByte(); Tall = r.ReadByte(); Mode = r.ReadByte();
            Clip = r.ReadByte(); Attack = r.ReadByte(); Roll = r.ReadByte(); Block = r.ReadByte(); Aim = r.ReadByte();
            Death = r.ReadByte(); Draw = r.ReadByte(); Pitch = r.ReadByte(); LookYaw = r.ReadByte();
            Flinch = r.ReadByte(); Mount = r.ReadByte();
        }
    }

    // Non-blocking, main-thread-only transport. A request must be confirmed locally by the host.
    internal sealed class LanLink : IDisposable
    {
        internal enum Stage { Offline, Hosting, Request, Joining, Accepting, Linked }
        enum Message : byte { Hello, Welcome, Position, Bye }
        internal const int Port = 47726;
        const uint Signature = 0x01454441; // ADE / protocol 1
        const int Header = 25, FrameSize = Header + 52;
        readonly byte[] incoming = new byte[FrameSize + 1], outgoing = new byte[FrameSize];
        readonly BinaryReader reader;
        readonly BinaryWriter writer;
        Socket socket;
        LanAdapter local;
        IPEndPoint peer;
        ulong ownId, otherId;
        uint nextSerial, seenSerial;
        bool host;
        double lastRx, nextTx, started;
        internal Stage State { get; private set; }
        internal LanFrame Remote { get; private set; }
        internal bool HasRemote { get; private set; }
        internal string Notice { get; private set; } = "";
        internal string PeerIP => peer?.Address.ToString() ?? "";
        internal string LocalIP => local.Address?.ToString() ?? "";

        internal LanLink()
        {
            reader = new BinaryReader(new MemoryStream(incoming, false));
            writer = new BinaryWriter(new MemoryStream(outgoing, true));
        }

        internal bool Open(LanAdapter adapter, string hostIp, double now)
        {
            Close("");
            local = adapter;
            host = hostIp == null;
            if (!host)
            {
                if (!local.Parse(hostIp, out var address))
                {
                    Notice = "請輸入同一個家用網路內另一台電腦的 IPv4 位址。";
                    return false;
                }
                peer = new IPEndPoint(address, Port);
            }
            try
            {
                socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                socket.Blocking = false;
                socket.ExclusiveAddressUse = true;
                socket.Bind(new IPEndPoint(local.Address, host ? Port : 0));
                ownId = BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0) | 1UL;
                started = lastRx = nextTx = now;
                State = host ? Stage.Hosting : Stage.Joining;
                return true;
            }
            catch (SocketException) { Close("無法開啟連線，請檢查家用網路或連接埠是否已被使用。"); }
            catch (NotSupportedException) { Close("此裝置無法使用區域網路連線。"); }
            return false;
        }
        internal void Confirm(double now)
        {
            if (State != Stage.Request) return;
            State = Stage.Accepting;
            nextTx = lastRx = now;
        }
        internal void Reject()
        {
            if (State != Stage.Request) return;
            NotifyLeave();
            Forget();
            State = Stage.Hosting;
            Notice = "已婉拒這次邀請。";
        }
        void Send(Message type, LanFrame frame)
        {
            if (peer == null || socket == null) return;
            writer.BaseStream.Position = 0;
            writer.Write(Signature);
            writer.Write((byte)type);
            writer.Write(ownId);
            writer.Write(otherId);
            writer.Write(++nextSerial);
            if (type == Message.Position) frame.Write(writer);
            socket.SendTo(outgoing, (int)writer.BaseStream.Position, SocketFlags.None, peer);
        }
        void Receive(IPEndPoint sender, int length, double now)
        {
            if (length != Header && length != FrameSize || (peer != null && !peer.Equals(sender))) return;
            if (peer == null && (State != Stage.Hosting || !local.Accepts(sender.Address))) return;
            reader.BaseStream.Position = 0;
            if (reader.ReadUInt32() != Signature) return;
            var type = (Message)reader.ReadByte();
            if (length != (type == Message.Position ? FrameSize : Header)) return;
            ulong from = reader.ReadUInt64(), to = reader.ReadUInt64();
            uint serial = reader.ReadUInt32();
            if (from == 0 || from == ownId || (otherId != 0 && from != otherId)) return;
            if (type == Message.Hello && host && to == 0)
            {
                if (State == Stage.Hosting)
                {
                    Notice = "";
                    peer = sender;
                    otherId = from;
                    State = Stage.Request;
                    started = lastRx = now;
                }
                if (State == Stage.Request) lastRx = now;
                return;
            }
            if (to != ownId) return;
            if (type == Message.Bye)
            {
                Close(State == Stage.Joining ? "對方未接受邀請。" : "同伴已離線。");
                return;
            }
            if (type == Message.Welcome && State == Stage.Joining)
            {
                State = Stage.Linked;
                otherId = from;
                nextTx = lastRx = now;
                return;
            }
            if (type != Message.Position || State != Stage.Linked && State != Stage.Accepting) return;
            if (HasRemote && unchecked((int)(serial - seenSerial)) <= 0) return;
            LanFrame frame = new LanFrame();
            frame.Read(reader);
            if (!frame.Valid) return;
            State = Stage.Linked;
            seenSerial = serial;
            lastRx = now;
            Remote = frame;
            HasRemote = true;
        }
        internal void Tick(double now, LanFrame localFrame)
        {
            if (socket == null) return;
            try
            {
                // Bound work per frame. A datagram larger than the exact schema is discarded.
                for (int i = 0; i < 12 && socket != null && socket.Poll(0, SelectMode.SelectRead); i++)
                {
                    EndPoint sender = new IPEndPoint(IPAddress.Any, 0);
                    int n = socket.ReceiveFrom(incoming, ref sender);
                    Receive((IPEndPoint)sender, n, now);
                }
                if (State == Stage.Offline || State == Stage.Hosting) return;
                if (State == Stage.Request)
                {
                    if (now - lastRx > 4 || now - started > 27) { Forget(); State = Stage.Hosting; }
                    return;
                }
                if (now - lastRx > (State == Stage.Joining ? 25 : 8)) { Close("連線逾時，請確認雙方使用相同版本並連上同一個家用網路。"); return; }
                if (now < nextTx) return;
                nextTx = now + (State == Stage.Linked ? .05 : .45);
                if (State == Stage.Joining) Send(Message.Hello, default);
                else if (State == Stage.Accepting) Send(Message.Welcome, default);
                else if (localFrame.Valid) Send(Message.Position, localFrame);
            }
            catch (SocketException e) when (e.SocketErrorCode == SocketError.WouldBlock || e.SocketErrorCode == SocketError.MessageSize) { }
            catch (SocketException) { Close("無法連上同伴，請確認對方已建立房間。"); }
        }
        void NotifyLeave()
        {
            if (otherId == 0) return;
            try { Send(Message.Bye, default); } catch (SocketException) { }
        }
        void Forget()
        {
            otherId = 0;
            peer = null;
            seenSerial = nextSerial = 0;
            HasRemote = false;
            Remote = default;
        }
        void Close(string note)
        {
            socket?.Dispose();
            socket = null;
            Forget();
            State = Stage.Offline;
            Notice = note;
        }
        internal void Leave() { NotifyLeave(); Close("已回到單人旅程。"); }
        public void Dispose() { Leave(); reader.Dispose(); writer.Dispose(); }
    }
}
