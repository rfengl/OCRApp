// See https://aka.ms/new-console-template for more information
using OCRApp;

if (args.Length == 0)
{
    Console.WriteLine("Usage: OCRApp <imagePath>");
    return;
}

string imagePath = args[0];

//string imagePath = @"C:\works\TestFiles2\TRC-3.png";
var text = await new OCRManager().ScanAsync(imagePath, false);

Console.WriteLine(text);