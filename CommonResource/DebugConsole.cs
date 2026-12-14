using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

public class DebugConsole
{
    [DllImport("kernel32.dll")]
    private static extern bool AllocConsole();

    [DllImport("kernel32.dll")]
    private static extern bool FreeConsole();

    private readonly object syncRoot = new object();
    private bool isOpen = false;

    public DebugConsole()
    {

    }

    public void Open()
    {
        /* 参考ページ：C#(Windows Formアプリケーション)でコンソールの表示、非表示、出力方法(Console.WriteLine())
         * https://github.com/murasuke/AllocConsoleCSharp
         */
        lock (syncRoot)
        {
            if (isOpen)
            {
                return;
            }

            // Console表示
            AllocConsole();
            // コンソールとstdoutの紐づけを行う。無くても初回は出力できるが、表示、非表示を繰り返すとエラーになる。
            Console.SetOut(TextWriter.Synchronized(new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true }));
            //コンソールの文字エンコードを指定。これがないとBVE本体からの情報が文字化けする。
            Console.OutputEncoding = Encoding.GetEncoding("utf-8");
            isOpen = true;
        }
    }

    public void Close()
    {
        lock (syncRoot)
        {
            if (!isOpen)
            {
                return;
            }

            // FreeConsole後も Console.Out は閉じたハンドルを指したままになり、
            // 他スレッドの書き込みが「ハンドルが無効です」になるため、先に出力先を捨て先へ切り替える。
            Console.SetOut(TextWriter.Synchronized(StreamWriter.Null));
            FreeConsole();
            isOpen = false;
        }
    }
}
