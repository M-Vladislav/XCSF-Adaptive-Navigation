# XCSF Adaptive Navigation

An educational C# simulation exploring **online function approximation and route selection under changing travel conditions**.

![Screenshot of the winter delivery simulation](docs/simulation.jpg)

## Research question

Can local, evolving prediction rules adapt the estimated cost of traveling along a city road when new measurements become available?

Two simulated delivery robots collect and deliver three orders. The user assigns deliveries; the routing component selects paths using the estimated travel times. XCSF predicts edge costs rather than planning the entire path itself.

## Architecture

- **Xcsf.Core** — population of local rules, prediction, training and evolution.
- **Xcsf.Navigation** — city graph, simulated observations, routing, dispatch and evaluation.
- **Xcsf.Navigation.Desktop** — interactive 3D visualization using Avalonia.
- **Xcsf.Navigation.Tests** — deterministic checks and comparative experiments.

The mathematical model is separate from the desktop interface. Prediction errors and missing rule coverage can be inspected independently of the visualization.

## Results

The experiments use a synthetic city, not real delivery data. The initial model is trained on 44 roads; 10 other roads are held out.

| Metric | Result |
| --- | ---: |
| Held-out road coverage | 9/10 |
| MAE on covered roads, historical conditions | 0.227 s |
| MAE on covered roads, changed shift conditions | 1.169 s |

In one paired dispatch scenario (plan 122), online updates changed a selected route and reduced simulated shift completion time from 147.5 s to 142.9 s (about 3.1%). Both versions delivered 2 of 3 orders on time. Other dispatch plans did not universally improve; this is a controlled comparison, not evidence of real-world gains.

See [experiment data](results/) for the measured and predicted values.

## Run locally

Requires the .NET 10 SDK. From the repository root:

```bash
dotnet build "XCSF.slnx"
dotnet run --project src/Xcsf.Navigation.Desktop
dotnet run --project tests/Xcsf.Navigation.Tests
```

The desktop interface is in Russian. The simulation is independent coursework; it is not affiliated with Yandex and is not a production robot controller.

## Limitations

The model was evaluated on synthetic data from one city with some repeated feature combinations. Missing predictions use a separate routing fallback and are excluded from MAE, not treated as zero error. The results should not be generalized to other maps or real robots without further experiments.
