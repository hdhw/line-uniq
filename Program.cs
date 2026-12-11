using LineUniq;
using System.Text;

Console.InputEncoding = new UTF8Encoding(false, true);
Console.OutputEncoding = new UTF8Encoding(false);
return CommandLine.Run(args, Console.In, Console.Out, Console.Error);
