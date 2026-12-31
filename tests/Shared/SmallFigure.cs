// 261230_code
// 261230_documentation
using Shvlchck.Core;
using Shvlchck.Graphics;

namespace Shvlchck.Tests.Shared;

/// <summary>Writes the pictures of somebody for a map that is seen from above: a plain square for each movement and side.</summary>
internal static class SmallFigure
{
    private const int CellsPerHit = 4;
    private const int CellSize = 2;
    private const int CellsPerRow = 16;

    private static readonly string[] Sides = ["down", "right", "up", "left"];

    /// <summary>
    /// Writes <c>figure.json</c> and <c>figure.png</c>. Standing repeats and has all sixteen sides with one cell each. Every other movement plays
    /// once and has four cells for each of the four main sides.
    /// </summary>
    public static void Write(string folder, params string[] movements)
    {
        List<string> animations =
        [
            .. Sides.SelectMany(side => new[] { side, $"{side}-1", $"{side}-2", $"{side}-3" })
                .Select((side, index) => Describe($"stand-{side}", repeats: true, index)),
        ];
        int next = animations.Count;

        foreach (string movement in movements)
        {
            foreach (string side in Sides)
            {
                animations.Add(Describe($"{movement}-{side}", repeats: false, [.. Enumerable.Range(next, CellsPerHit)]));
                next += CellsPerHit;
            }
        }

        File.WriteAllText(Path.Combine(folder, "figure.json"), $$"""
            {
              "formatVersion": 1, "picture": "figure.png", "pixelsPerUnit": 2,
              "frame": { "width": {{CellSize}}, "height": {{CellSize}}, "originX": 1, "originY": 1 },
              "animations": { {{string.Join(", ", animations)}} }
            }
            """);
        Image picture = new(CellSize * CellsPerRow, CellSize * ((next + CellsPerRow - 1) / CellsPerRow));

        for (int y = 0; y < picture.Height; y++)
        {
            for (int x = 0; x < picture.Width; x++)
            {
                picture.SetPixel(x, y, new Color(1f, 0f, 0f));
            }
        }

        picture.SavePng(Path.Combine(folder, "figure.png"));
    }

    private static string Describe(string name, bool repeats, params int[] cells)
    {
        return $$"""
            "{{name}}": { "framesPerSecond": 10, "repeats": {{(repeats ? "true" : "false")}}, "moments": [], "cells": [{{string.Join(", ", cells)}}] }
            """;
    }
}
