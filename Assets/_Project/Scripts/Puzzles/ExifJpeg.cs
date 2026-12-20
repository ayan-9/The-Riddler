using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Riddler.Puzzles
{
    /// <summary>
    /// Writes a genuine EXIF APP1 segment (TIFF little-endian, IFD0 + Exif IFD + GPS IFD) so exported
    /// evidence photos can be read with ExifTool, Windows Explorer > Properties, CyberChef, etc.
    /// </summary>
    public static class ExifJpeg
    {
        class Entry { public ushort tag, type; public uint count; public byte[] data; }

        const ushort ASCII = 2, SHORT = 3, LONG = 4, RATIONAL = 5, BYTE = 1;

        static Entry Ascii(ushort tag, string s) { var b = Encoding.ASCII.GetBytes((s ?? "") + "\0"); return new Entry { tag = tag, type = ASCII, count = (uint)b.Length, data = b }; }
        static Entry Long(ushort tag, uint v) => new Entry { tag = tag, type = LONG, count = 1, data = BitConverter.GetBytes(v) };
        static Entry Bytes(ushort tag, params byte[] v) => new Entry { tag = tag, type = BYTE, count = (uint)v.Length, data = v };
        static Entry Rationals(ushort tag, params (uint n, uint d)[] v)
        {
            var ms = new MemoryStream();
            foreach (var r in v) { ms.Write(BitConverter.GetBytes(r.n), 0, 4); ms.Write(BitConverter.GetBytes(r.d), 0, 4); }
            return new Entry { tag = tag, type = RATIONAL, count = (uint)v.Length, data = ms.ToArray() };
        }

        static (uint, uint)[] Dms(double dec)
        {
            dec = Math.Abs(dec);
            uint d = (uint)dec; double mf = (dec - d) * 60; uint m = (uint)mf; double s = (mf - m) * 60;
            return new[] { (d, 1u), (m, 1u), ((uint)Math.Round(s * 10000), 10000u) };
        }

        static int IfdSize(List<Entry> e)
        {
            int size = 2 + e.Count * 12 + 4;
            foreach (var x in e) if (x.data.Length > 4) size += x.data.Length + (x.data.Length & 1);
            return size;
        }

        static void WriteIfd(BinaryWriter w, List<Entry> entries, int ifdOffset)
        {
            entries.Sort((a, b) => a.tag.CompareTo(b.tag));
            int dataOffset = ifdOffset + 2 + entries.Count * 12 + 4;
            var data = new MemoryStream();
            w.Write((ushort)entries.Count);
            foreach (var e in entries)
            {
                w.Write(e.tag); w.Write(e.type); w.Write(e.count);
                if (e.data.Length <= 4)
                {
                    var v = new byte[4]; Array.Copy(e.data, v, e.data.Length); w.Write(v);
                }
                else
                {
                    w.Write((uint)(dataOffset + data.Length));
                    data.Write(e.data, 0, e.data.Length);
                    if ((e.data.Length & 1) == 1) data.WriteByte(0);
                }
            }
            w.Write(0u); // no next IFD
            w.Write(data.ToArray());
        }

        public static byte[] BuildExifSegment(EvidenceDoc doc)
        {
            double lat = PuzzleSolvers.ParseDms(doc.Meta("GPSLatitude"));
            double lon = PuzzleSolvers.ParseDms(doc.Meta("GPSLongitude"));
            uint alt = uint.TryParse((doc.Meta("GPSAltitude") ?? "0").Split(' ')[0], out var a) ? a : 0;

            var ifd0 = new List<Entry>
            {
                Ascii(0x010E, doc.Meta("ImageDescription")), Ascii(0x010F, doc.Meta("Make")), Ascii(0x0110, doc.Meta("Model")),
                Ascii(0x0131, doc.Meta("Software")), Ascii(0x013B, doc.Meta("Artist")),
                Long(0x8769, 0), Long(0x8825, 0)
            };
            var exif = new List<Entry> { Ascii(0x9003, doc.Meta("DateTimeOriginal")), Ascii(0x9004, doc.Meta("DateTimeOriginal")) };
            var gps = new List<Entry>
            {
                Bytes(0x0000, 2, 3, 0, 0),
                Ascii(0x0001, doc.Meta("GPSLatitudeRef") ?? "N"), Rationals(0x0002, Dms(lat)),
                Ascii(0x0003, doc.Meta("GPSLongitudeRef") ?? "E"), Rationals(0x0004, Dms(lon)),
                Bytes(0x0005, 0), Rationals(0x0006, (alt, 1u))
            };
            int ifd0Off = 8;
            int exifOff = ifd0Off + IfdSize(ifd0);
            int gpsOff = exifOff + IfdSize(exif);
            ifd0[5] = Long(0x8769, (uint)exifOff);
            ifd0[6] = Long(0x8825, (uint)gpsOff);

            var tiff = new MemoryStream();
            var w = new BinaryWriter(tiff);
            w.Write((byte)'I'); w.Write((byte)'I'); w.Write((ushort)42); w.Write((uint)ifd0Off);
            WriteIfd(w, ifd0, ifd0Off);
            WriteIfd(w, exif, exifOff);
            WriteIfd(w, gps, gpsOff);
            w.Flush();
            var tiffBytes = tiff.ToArray();

            var seg = new MemoryStream();
            int len = 2 + 6 + tiffBytes.Length;
            seg.WriteByte(0xFF); seg.WriteByte(0xE1);
            seg.WriteByte((byte)(len >> 8)); seg.WriteByte((byte)(len & 0xFF));
            seg.Write(Encoding.ASCII.GetBytes("Exif\0\0"), 0, 6);
            seg.Write(tiffBytes, 0, tiffBytes.Length);
            return seg.ToArray();
        }

        /// <summary>Insert an APP1 segment directly after the JPEG SOI marker (and after JFIF APP0 if present).</summary>
        public static byte[] Insert(byte[] jpeg, byte[] app1)
        {
            int pos = 2;
            if (jpeg.Length > 4 && jpeg[2] == 0xFF && jpeg[3] == 0xE0) pos = 4 + ((jpeg[4] << 8) | jpeg[5]);
            var o = new byte[jpeg.Length + app1.Length];
            Array.Copy(jpeg, 0, o, 0, pos);
            Array.Copy(app1, 0, o, pos, app1.Length);
            Array.Copy(jpeg, pos, o, pos + app1.Length, jpeg.Length - pos);
            return o;
        }

        /// <summary>Minimal reader used by tests to prove the segment round-trips.</summary>
        public static (double lat, double lon) ParseGps(byte[] seg)
        {
            int t = 10; // FF E1 len(2) "Exif\0\0"
            uint U32(int o) => BitConverter.ToUInt32(seg, t + o);
            ushort U16(int o) => BitConverter.ToUInt16(seg, t + o);
            int ifd0 = (int)U32(4);
            int gpsOff = 0;
            int n = U16(ifd0);
            for (int i = 0; i < n; i++) { int e = ifd0 + 2 + i * 12; if (U16(e) == 0x8825) gpsOff = (int)U32(e + 8); }
            double lat = 0, lon = 0;
            n = U16(gpsOff);
            for (int i = 0; i < n; i++)
            {
                int e = gpsOff + 2 + i * 12; ushort tag = U16(e);
                if (tag == 2 || tag == 4)
                {
                    int off = (int)U32(e + 8);
                    double v = U32(off) / (double)U32(off + 4) + U32(off + 8) / (double)U32(off + 12) / 60.0 + U32(off + 16) / (double)U32(off + 20) / 3600.0;
                    if (tag == 2) lat = v; else lon = v;
                }
            }
            return (lat, lon);
        }
    }
}
