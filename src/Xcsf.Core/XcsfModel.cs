namespace Xcsf.Core;

public sealed record XcsfOptions(int PopulationLimit = 50, double LearningRate = 0.18,
    double ErrorTolerance = 1, double CrossoverProbability = 0.6, double MutationProbability = 0.15)
{
    internal void Validate()
    {
        if (PopulationLimit < 2 || !(LearningRate > 0 && LearningRate <= 1) ||
            !double.IsFinite(ErrorTolerance) || ErrorTolerance <= 0 ||
            !(CrossoverProbability >= 0 && CrossoverProbability <= 1) ||
            !(MutationProbability >= 0 && MutationProbability <= 1))
            throw new ArgumentOutOfRangeException(nameof(XcsfOptions));
    }
}

public readonly record struct Contribution(int RuleId, double Value, double Fitness);
public sealed record Prediction(IReadOnlyList<Contribution> Rules)
{
    public double? Value => WeightedMean(Rules);

    public static double? WeightedMean(IReadOnlyList<Contribution> rules)
    {
        double weighted = 0, sum = 0;
        foreach (var rule in rules)
        {
            weighted += rule.Value * rule.Fitness;
            sum += rule.Fitness;
        }
        return sum > 0 ? weighted / sum : null;
    }
}

public sealed record RuleSnapshot(int Id, double[] Lower, double[] Upper, double[] Weights,
    double Error, double Fitness, int Experience);
public sealed record TrainingStep(Prediction BeforeUpdate, int? CreatedRule);
public sealed record EvolutionStep(int ParentA, int ParentB, int ChildA, int ChildB);

/// <summary>Scalar XCSF model. Input components must be in [0,1].</summary>
public sealed class XcsfModel
{
    private readonly List<ClassifierRule> population = [];
    private readonly Random random;
    private readonly XcsfOptions options;
    private readonly int dimensions;
    private int nextId;

    public XcsfModel(int dimensions, int seed, XcsfOptions? options = null)
    {
        if (dimensions < 1) throw new ArgumentOutOfRangeException(nameof(dimensions));
        this.dimensions = dimensions;
        this.options = options ?? new();
        this.options.Validate();
        random = new(seed);
    }

    public int Count => population.Count;
    public RuleSnapshot[] Snapshot() => population.Select(r => r.Snapshot()).ToArray();

    // Копируем правила вместе со статистикой. Для покрытия новых точек
    // обе ветви эксперимента начинают с равных состояний генератора.
    public XcsfModel CopyForOnlineLearning()
    {
        var copy = new XcsfModel(dimensions, 137, options) { nextId = nextId };
        copy.population.AddRange(population.Select(rule => rule.CloneState()));
        return copy;
    }

    public Prediction Predict(ReadOnlySpan<double> input)
    {
        Validate(input);
        List<Contribution> hits = [];
        foreach (var rule in population)
            if (rule.Matches(input))
                hits.Add(new(rule.Id, rule.Predict(input), rule.Fitness));
        return new(hits.AsReadOnly());
    }

    public TrainingStep Train(ReadOnlySpan<double> input, double target)
    {
        Validate(input);
        if (!double.IsFinite(target)) throw new ArgumentOutOfRangeException(nameof(target));
        List<ClassifierRule> hits = [];
        foreach (var rule in population)
            if (rule.Matches(input)) hits.Add(rule);

        int? created = null;
        if (hits.Count == 0)
        {
            var rule = ClassifierRule.Cover(++nextId, input, random, options.PopulationLimit);
            Insert(rule);
            hits.Add(rule);
            created = rule.Id;
        }

        var before = new Contribution[hits.Count];
        var accuracy = new double[hits.Count];
        for (int i = 0; i < hits.Count; i++)
        {
            var rule = hits[i];
            double value = rule.Predict(input);
            before[i] = new(rule.Id, value, rule.Fitness);
            rule.Learn(input, target - value, options.LearningRate);
            accuracy[i] = rule.Error <= options.ErrorTolerance ? 1 :
                Math.Max(1e-12, 0.1 * Math.Pow(options.ErrorTolerance / rule.Error, 4));
        }
        // Точности нормируются только среди правил, которые сработали на этом входе.
        double total = accuracy.Sum();
        for (int i = 0; i < hits.Count; i++)
            hits[i].UpdateFitness(accuracy[i] / total, options.LearningRate);
        return new(new(before), created);
    }

    /// <summary>One reproduction event after the training passes scheduled by the caller.</summary>
    public EvolutionStep? Evolve()
    {
        if (Count == 0) return null;
        var a = SelectParent();
        var b = SelectParent();
        var first = a.Copy(++nextId);
        var second = b.Copy(++nextId);
        if (random.NextDouble() < options.CrossoverProbability)
            first.CrossWith(second, random);
        first.Mutate(random, options.MutationProbability);
        second.Mutate(random, options.MutationProbability);
        // Reserve both slots before admitting the children.
        while (Count + 2 > options.PopulationLimit) DeleteOne();
        population.Add(first);
        population.Add(second);
        return new(a.Id, b.Id, first.Id, second.Id);
    }

    private ClassifierRule SelectParent()
    {
        double ticket = random.NextDouble() * population.Sum(r => r.Fitness);
        foreach (var rule in population)
            if ((ticket -= rule.Fitness) <= 0) return rule;
        return population[^1];
    }

    private void Insert(ClassifierRule rule)
    {
        if (Count >= options.PopulationLimit) DeleteOne();
        population.Add(rule);
    }

    private void DeleteOne()
    {
        // Prefer retaining the fitter rule among two random candidates.
        int a = random.Next(Count), b = random.Next(Count);
        population.RemoveAt(population[a].Fitness < population[b].Fitness ? a : b);
    }

    private void Validate(ReadOnlySpan<double> input)
    {
        if (input.Length != dimensions) throw new ArgumentException("Неверная размерность входа.");
        foreach (double x in input)
            if (!(x >= 0 && x <= 1)) throw new ArgumentOutOfRangeException(nameof(input));
    }
}
