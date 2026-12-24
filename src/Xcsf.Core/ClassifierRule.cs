namespace Xcsf.Core;

internal sealed class ClassifierRule
{
    private readonly double[] lower, upper, weights;
    public int Id { get; }
    public double Error { get; private set; }
    public double Fitness { get; private set; } = 1;
    public int Experience { get; private set; }

    private ClassifierRule(int id, double[] lower, double[] upper, double[] weights)
    {
        Id = id;
        this.lower = lower;
        this.upper = upper;
        this.weights = weights;
    }

    public static ClassifierRule Cover(int id, ReadOnlySpan<double> x, Random random, int populationLimit)
    {
        var lo = new double[x.Length];
        var hi = new double[x.Length];
        // Scale initial rule volume with input dimension and the population budget.
        double radius = 0.5 * Math.Pow(Math.Min(1, 4.0 / populationLimit), 1.0 / x.Length);
        for (int i = 0; i < x.Length; i++)
        {
            lo[i] = Math.Max(0, x[i] - radius * (0.6 + 0.8 * random.NextDouble()));
            hi[i] = Math.Min(1, x[i] + radius * (0.6 + 0.8 * random.NextDouble()));
        }
        return new(id, lo, hi, new double[x.Length + 1]);
    }

    public bool Matches(ReadOnlySpan<double> x)
    {
        for (int i = 0; i < lower.Length; i++)
            if (x[i] < lower[i] || x[i] > upper[i]) return false;
        return true;
    }

    // Center and scale each local coordinate for comparable learning across interval sizes.
    private double Feature(double x, int i) => (2 * x - upper[i] - lower[i]) / (upper[i] - lower[i]);

    public double Predict(ReadOnlySpan<double> x)
    {
        double result = weights[0];
        for (int i = 0; i < x.Length; i++) result += weights[i + 1] * Feature(x[i], i);
        return result;
    }

    public void Learn(ReadOnlySpan<double> x, double residual, double rate)
    {
        Experience++;
        Error += (Math.Abs(residual) - Error) * Math.Max(rate, 1.0 / Experience);
        double norm = 1;
        for (int i = 0; i < x.Length; i++) norm += Math.Pow(Feature(x[i], i), 2);
        double adjustment = rate * residual / norm;
        weights[0] += adjustment;
        for (int i = 0; i < x.Length; i++) weights[i + 1] += adjustment * Feature(x[i], i);
    }

    public void UpdateFitness(double relativeAccuracy, double rate) =>
        Fitness += rate * (relativeAccuracy - Fitness);

    public ClassifierRule CloneState() =>
        new(Id, (double[])lower.Clone(), (double[])upper.Clone(), (double[])weights.Clone())
        { Error = Error, Fitness = Fitness, Experience = Experience };

    public ClassifierRule Copy(int id) =>
        new(id, (double[])lower.Clone(), (double[])upper.Clone(), (double[])weights.Clone())
        { Error = Error, Fitness = Math.Max(1e-8, Fitness * .5) };

    public void CrossWith(ClassifierRule other, Random random)
    {
        for (int i = 0; i < lower.Length; i++)
        {
            if (random.Next(2) == 0) continue;
            (lower[i], other.lower[i]) = (other.lower[i], lower[i]);
            (upper[i], other.upper[i]) = (other.upper[i], upper[i]);
            (weights[i + 1], other.weights[i + 1]) = (other.weights[i + 1], weights[i + 1]);
        }
    }

    public void Mutate(Random random, double probability)
    {
        for (int i = 0; i < lower.Length; i++)
        {
            if (random.NextDouble() >= probability) continue;
            double width = upper[i] - lower[i];
            lower[i] = Math.Clamp(lower[i] + (random.NextDouble() - .5) * width, 0, upper[i] - Math.Min(.01, width / 2));
            upper[i] = Math.Clamp(upper[i] + (random.NextDouble() - .5) * width, lower[i] + Math.Min(.01, width / 2), 1);
        }
    }

    public RuleSnapshot Snapshot() => new(Id, (double[])lower.Clone(), (double[])upper.Clone(),
        (double[])weights.Clone(), Error, Fitness, Experience);
}
