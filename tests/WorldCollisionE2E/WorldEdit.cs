using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal sealed record WorldEdit(string Kind, string Uid, string Asset, double X, double Z, double Rot, double Scale);
