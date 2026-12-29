using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Finds what no longer hangs on to a body. Bone holds it together: every separate stretch of bone claims the flesh nearest to it, and
/// everything that isn't claimed by the main one has come off. The same body always splits the same way, on every machine.
/// </summary>
public class PixelSplitter
{
    private const int SmallestBone = 3; // Pixels; a crumb of bone holds nothing together

    private readonly int[] labels = new int[PixelBody.TotalPixels];
    private readonly Queue<int> open = new();
    private readonly List<int> neighbors = new();

    /// <summary>
    /// Every loose piece, as lists of pixel numbers. Empty when the body still holds together.
    /// </summary>
    public List<List<int>> FindLoosePieces(PixelBody body)
    {
        System.Array.Clear(labels, 0, labels.Length);

        int count = LabelBones(body, out int main);
        List<List<int>> pieces = new();
        if (count == 0) return pieces;

        SpreadIntoFlesh(body);
        count = LabelScraps(body, count);

        for (int i = 0; i <= count; i++) pieces.Add(new List<int>());
        foreach (int i in body.GetBodyPixels())
        {
            if (labels[i] > 0 && labels[i] != main) pieces[labels[i]].Add(i);
        }

        pieces.RemoveAll(piece => piece.Count == 0);
        return pieces;
    }

    // The main stretch is the one with the most of the torso's bone, or the biggest when there is no torso
    private int LabelBones(PixelBody body, out int main)
    {
        int count = 0;
        int best = -1;
        main = 0;

        foreach (int i in body.GetBodyPixels())
        {
            if (labels[i] != 0 || !body.IsBone(i)) continue;

            count++;
            List<int> bone = Fill(body, i, count, true);
            if (bone.Count < SmallestBone)
            {
                foreach (int pixel in bone) labels[pixel] = -1;
                count--;
                continue;
            }

            int weight = bone.Count;
            foreach (int pixel in bone)
            {
                if (PixelBody.GetSegment(pixel) == BodySegment.Torso) weight += PixelBody.TotalPixels;
            }

            if (weight <= best) continue;
            best = weight;
            main = count;
        }

        foreach (int i in body.GetBodyPixels())
        {
            if (labels[i] < 0) labels[i] = 0;
        }

        return count;
    }

    private void SpreadIntoFlesh(PixelBody body)
    {
        open.Clear();
        foreach (int i in body.GetBodyPixels())
        {
            if (labels[i] > 0) open.Enqueue(i);
        }

        while (open.Count > 0)
        {
            int pixel = open.Dequeue();
            PixelBody.GetNeighbors(pixel, neighbors);

            foreach (int neighbor in neighbors)
            {
                if (labels[neighbor] != 0 || !body.IsShown(neighbor)) continue;

                labels[neighbor] = labels[pixel];
                open.Enqueue(neighbor);
            }
        }
    }

    // Flesh that touches no bone at all
    private int LabelScraps(PixelBody body, int count)
    {
        foreach (int i in body.GetBodyPixels())
        {
            if (labels[i] != 0 || !body.IsShown(i)) continue;

            count++;
            Fill(body, i, count, false);
        }

        return count;
    }

    private List<int> Fill(PixelBody body, int start, int label, bool isBoneOnly)
    {
        List<int> filled = new() { start };
        labels[start] = label;

        for (int i = 0; i < filled.Count; i++)
        {
            PixelBody.GetNeighbors(filled[i], neighbors);

            foreach (int neighbor in neighbors)
            {
                bool isPart = isBoneOnly ? body.IsBone(neighbor) : body.IsShown(neighbor);
                if (labels[neighbor] != 0 || !isPart) continue;

                labels[neighbor] = label;
                filled.Add(neighbor);
            }
        }

        return filled;
    }
}
