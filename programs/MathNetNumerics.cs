using System;
using MathNet.Numerics.LinearAlgebra;

class Program
{
    static void Main()
    {
        var a = Matrix<double>.Build.DenseOfArray(new double[,] { { 3, 2 }, { 1, 4 } });
        var b = Vector<double>.Build.Dense(new double[] { 7, 9 });
        var x = a.Solve(b);
        Console.WriteLine($"det={a.Determinant():F2} x=({x[0]:F2},{x[1]:F2})");
    }
}
