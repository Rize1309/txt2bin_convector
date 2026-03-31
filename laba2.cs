using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace LabConverter
{
    abstract class Record : IComparable<Record>
    {
        public static int SortIndex = -1;
        public static string Separator = " ";
        public abstract Record str2rec(string line, int lineNumber); // Рядок -> Об'єкт
        public abstract string rec2str();                            // Об'єкт -> Рядок
        public abstract Record bin2rec(BinaryReader br);             // Бінарний потік -> Об'єкт
        public abstract void rec2bin(BinaryWriter bw);               // Об'єкт -> Бінарний потік
        
        protected abstract IComparable GetField(int index);
        public abstract int FieldCount { get; }
        public int CompareTo(Record other)
        {
            if (SortIndex < 0 || SortIndex >= FieldCount) return 0; 
            return GetField(SortIndex).CompareTo(other.GetField(SortIndex));
        }
    }
    class Int2Record : Record
    {
        int A, B;
        public override int FieldCount => 2;

        public override Record str2rec(string line, int lineNumber)
        {
            var parts = line.Split(new[] { Separator }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2) throw new FormatException($"Рядок {lineNumber}: очікується 2 поля.");
            return new Int2Record { 
                A = int.Parse(parts[0].Trim()), 
                B = int.Parse(parts[1].Trim()) 
            };
        }

        public override string rec2str() => $"{A}{Separator}{B}";
        
        public override Record bin2rec(BinaryReader br) => new Int2Record { A = br.ReadInt32(), B = br.ReadInt32() };
        
        public override void rec2bin(BinaryWriter bw) { bw.Write(A); bw.Write(B); }

        protected override IComparable GetField(int index) => index == 0 ? A : B;
    }

    class Int3Record : Record
    {
        int A, B, C;
        public override int FieldCount => 3;

        public override Record str2rec(string line, int lineNumber)
        {
            var parts = line.Split(new[] { Separator }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 3) throw new FormatException($"Рядок {lineNumber}: очікується 3 поля.");
            return new Int3Record { 
                A = int.Parse(parts[0].Trim()), 
                B = int.Parse(parts[1].Trim()), 
                C = int.Parse(parts[2].Trim()) 
            };
        }

        public override string rec2str() => $"{A}{Separator}{B}{Separator}{C}";

        public override Record bin2rec(BinaryReader br) => new Int3Record { A = br.ReadInt32(), B = br.ReadInt32(), C = br.ReadInt32() };

        public override void rec2bin(BinaryWriter bw) { bw.Write(A); bw.Write(B); bw.Write(C); }

        protected override IComparable GetField(int index) => index switch { 0 => A, 1 => B, 2 => C, _ => A };
    }

    class Double2Record : Record
    {
        double A, B;
        public override int FieldCount => 2;

        private double ParseD(string s) => double.Parse(s.Trim().Replace(',', '.'), CultureInfo.InvariantCulture);

        public override Record str2rec(string line, int lineNumber)
        {
            var parts = line.Split(new[] { Separator }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2) throw new FormatException($"Рядок {lineNumber}: очікується 2 поля.");
            return new Double2Record { A = ParseD(parts[0]), B = ParseD(parts[1]) };
        }

        public override string rec2str() => $"{A}{Separator}{B}";

        public override Record bin2rec(BinaryReader br) => new Double2Record { A = br.ReadDouble(), B = br.ReadDouble() };

        public override void rec2bin(BinaryWriter bw) { bw.Write(A); bw.Write(B); }

        protected override IComparable GetField(int index) => index == 0 ? A : B;
    }

    class Double3Record : Record
    {
        double A, B, C;
        public override int FieldCount => 3;

        private double ParseD(string s) => double.Parse(s.Trim().Replace(',', '.'), CultureInfo.InvariantCulture);

        public override Record str2rec(string line, int lineNumber)
        {
            var parts = line.Split(new[] { Separator }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 3) throw new FormatException($"Рядок {lineNumber}: очікується 3 поля.");
            return new Double3Record { A = ParseD(parts[0]), B = ParseD(parts[1]), C = ParseD(parts[2]) };
        }

        public override string rec2str() => $"{A}{Separator}{B}{Separator}{C}";

        public override Record bin2rec(BinaryReader br) => new Double3Record { A = br.ReadDouble(), B = br.ReadDouble(), C = br.ReadDouble() };

        public override void rec2bin(BinaryWriter bw) { bw.Write(A); bw.Write(B); bw.Write(C); }

        protected override IComparable GetField(int index) => index switch { 0 => A, 1 => B, 2 => C, _ => A };
    }
    class Program
    {
        static int txt2bin(TextReader tr, BinaryWriter bw, bool sort, Record rec, bool verbose)
        {
            string r;
            int errors = 0, lineNum = 0;
            List<Record> ls = new List<Record>();

            while ((r = tr.ReadLine()) != null)
            {
                lineNum++;
                string trimmed = r.Trim();
                if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith("#")) continue; 

                try {
                    ls.Add(rec.str2rec(trimmed, lineNum)); 
                } 
                catch (Exception ex) {
                    errors++;
                    if (verbose) Console.Error.WriteLine($"[Помилка CSV] {ex.Message}");
                }
            }

            if (sort) ls.Sort(); 

            for (int i = 0; i < ls.Count; i++) {
                ls[i].rec2bin(bw); 
            }
            return errors;
        }
        static int bin2txt(BinaryReader br, TextWriter tw, bool sort, Record rec, bool verbose)
        {
            int errors = 0, recNum = 0;
            List<Record> ls = new List<Record>();

            while (br.BaseStream.Position < br.BaseStream.Length)
            {
                recNum++;
                try {
                    ls.Add(rec.bin2rec(br)); 
                } 
                catch (Exception ex) {
                    errors++;
                    if (verbose) Console.Error.WriteLine($"[Помилка BIN] Запис {recNum}: {ex.Message}");
                    break;
                }
            }

            if (sort) ls.Sort();

            for (int i = 0; i < ls.Count; i++) {
                tw.WriteLine(ls[i].rec2str()); 
            }
            return errors;
        }

        static int Main(string[] args)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            if (args.Length == 0 || args.Contains("-?") || args.Contains("-help")) {
                PrintHelp();
                return 1;
            }

            bool verbose = args.Contains("-v");
            bool isThree = args.Contains("-3");
            bool isDouble = args.Contains("-double");
            bool doTxt2Bin = args.Contains("-txt2bin");
            bool doBin2Txt = args.Contains("-bin2txt");
            string fileName = "";

            for (int i = 0; i < args.Length; i++) {
                if (args[i] == "-sep" && i + 1 < args.Length) Record.Separator = args[++i];
                if (args[i] == "-s" && i + 1 < args.Length) Record.SortIndex = int.Parse(args[++i]);
                if (args[i] == "-f" && i + 1 < args.Length) fileName = args[++i]; // Це ТІЛЬКИ для .bin файлу!
            }

            try
            {
                if (string.IsNullOrEmpty(fileName)) throw new ArgumentException("Не вказано двійковий файл (-f FLNM)");

               
                Record dummyRec = (isDouble, isThree) switch {
                    (false, false) => new Int2Record(),
                    (false, true)  => new Int3Record(),
                    (true, false)  => new Double2Record(),
                    (true, true)   => new Double3Record()
                };

                int errorCount = 0;
                var startTime = DateTime.Now;
                bool sort = Record.SortIndex >= 0;

                if (doTxt2Bin)
                {
                    using (TextReader tr = Console.In)
                    using (BinaryWriter bw = new BinaryWriter(File.Open(fileName, FileMode.Create)))
                    {
                        errorCount = txt2bin(tr, bw, sort, dummyRec, verbose);
                    }
                }
                else if (doBin2Txt)
                {
                    if (!File.Exists(fileName)) throw new FileNotFoundException("Двійковий файл не знайдено.");
                    using (BinaryReader br = new BinaryReader(File.Open(fileName, FileMode.Open)))
                    using (TextWriter tw = Console.Out)
                    {
                        errorCount = bin2txt(br, tw, sort, dummyRec, verbose);
                    }
                }
                else {
                    throw new ArgumentException("Потрібно вказати напрямок конвертації (-txt2bin або -bin2txt)");
                }

                if (verbose) Console.Error.WriteLine($"Час роботи: {(DateTime.Now - startTime).TotalMilliseconds} мс");

                return errorCount > 0 ? 2 : 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Критична помилка: {ex.Message}");
                return 2;
            }
        }



    static void PrintHelp()
    {
        Console.WriteLine("Додаток для конвертації текстових записів в двійкові і навпаки.");
        Console.WriteLine("Використання:");
        Console.WriteLine("  a.exe [-?] [-v] [-s NNN] [-sep SEP] [-3] [-double] {-txt2bin | -bin2txt} -f FLNM");
        Console.WriteLine();
        Console.WriteLine("Параметри:");
        Console.WriteLine("  -help     Видача поточного екрану");
        Console.WriteLine("  -?        Видача поточного екрану");
        Console.WriteLine("  -v        Видача помилок у файлі і часу роботи програми");
        Console.WriteLine("  -sep SEP  Задати роздільник. Замовчування - символ пробілу");
        Console.WriteLine("  -txt2bin  Напрямок конвертації - з текстового в двійковий");
        Console.WriteLine("  -bin2txt  Напрямок конвертації - з двійкового в текстовий");
        Console.WriteLine("  -3        Записи складаються з трьох чисел (замовчування з двох)");
        Console.WriteLine("  -double   Записи складаються з дійсних чисел (замовчування з цілих)");
        Console.WriteLine("  -s NNN    NNN номер поля для сортування записів");
        Console.WriteLine("  -f FLNM   FLNM ім'я файлу (двійкового)");
    }
}
}