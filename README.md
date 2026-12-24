# XCSF: evolutionary local function approximation

A C# implementation of XCSF (an accuracy-based learning classifier system with function approximation), with a reproducible experiment on adaptive travel-time prediction.

## Mathematical problem

Given a stream of observations $(\mathbf{x}, y)$, where $\mathbf{x}\in[0,1]^d$ and $y\in\mathbb{R}$, approximate an unknown function $f(\mathbf{x})$ and update the approximation as observations arrive.

Instead of fitting one global function, XCSF maintains a population of local models. Each rule has a condition defining its region of validity, prediction coefficients, an estimate of prediction error, and fitness.

## How the algorithm works

### 1. Matching and local prediction

A rule $i$ matches an input when every coordinate lies inside its interval:

$$
l_{ij} \le x_j \le u_{ij}, \qquad j=1,\ldots,d.
$$

This implementation rescales the input within the rule's region and evaluates an affine function:

$$
z_{ij}=\frac{2x_j-u_{ij}-l_{ij}}{u_{ij}-l_{ij}},\qquad
p_i(\mathbf{x})=w_{i0}+\sum_{j=1}^d w_{ij}z_{ij}.
$$

### 2. Aggregate prediction

The matching rules contribute to the output in proportion to their fitness $F_i$:

$$
\widehat{y}(\mathbf{x})=\frac{\sum_{i\in M(\mathbf{x})} F_i p_i(\mathbf{x})}{\sum_{i\in M(\mathbf{x})} F_i}.
$$

An uncovered input produces no prediction. During training, covering creates a new local rule when necessary.

### 3. Online learning

When the target $y$ becomes available, each matching rule computes its residual $e_i=y-p_i(\mathbf{x})$. Its coefficients are updated by a normalized least-mean-squares step, with $\boldsymbol{\phi}_i=(1,z_{i1},\ldots,z_{id})$:

$$
\mathbf{w}_i \leftarrow \mathbf{w}_i + \eta\frac{e_i}{\lVert\boldsymbol{\phi}_i\rVert^2}\boldsymbol{\phi}_i.
$$

The rule also updates its estimated absolute prediction error. Fitness moves toward relative accuracy within the matching set: more accurate rules receive a larger share of the aggregate prediction.

### 4. Evolution of rules

The genetic algorithm selects parents with probability proportional to fitness, applies crossover and mutation, and removes rules to respect the population limit. This changes the regions and local predictors used by the model.

In the experiment, genetic evolution runs during initial training. During the simulated shift, online observations update model coefficients and can create new covering rules; genetic reproduction is not run during that phase.

## Application and experimental design

The application is a synthetic city graph with 30 vertices and 54 roads. The feature vector consists of normalized road length and snow coverage, while the target is observed travel time in seconds. XCSF predicts edge costs; Dijkstra's algorithm uses those predictions to select routes. The two components have distinct roles.

- **Training:** 44 roads, 40 epochs, 1,760 observations.
- **Holdout:** 10 roads excluded from every training epoch.
- **Controlled comparison:** identical starting model and dispatch plans with adaptive updates enabled or disabled.

| Metric | Result |
| --- | ---: |
| Held-out road coverage | 9/10 |
| MAE on covered roads, historical conditions | 0.227 s |
| MAE on covered roads, changed shift conditions | 1.169 s |

In one paired dispatch scenario (plan 122), online updates changed a selected route and reduced simulated shift completion time from 147.5 s to 142.9 s (about 3.1%). Both versions delivered 2 of 3 orders on time. Other dispatch plans did not universally improve; this is a controlled comparison, not evidence of real-world gains.

See the [experiment data](results/) for measured and predicted values.

## Implementation

- [Xcsf.Core](src/Xcsf.Core/) — local rules, prediction, training and evolution; independent of the application.
- [Xcsf.Navigation](src/Xcsf.Navigation/) — synthetic observations, routing, dispatch and evaluation.
- [Xcsf.Navigation.Desktop](src/Xcsf.Navigation.Desktop/) — interactive visualization using Avalonia.
- [Xcsf.Navigation.Tests](tests/Xcsf.Navigation.Tests/) — deterministic checks and comparative experiments.

## Run locally

Requires the .NET 10 SDK. From the repository root:

```bash
dotnet build "XCSF.slnx"
dotnet run --project tests/Xcsf.Navigation.Tests
dotnet run --project src/Xcsf.Navigation.Desktop
```

The desktop interface is in Russian. This is independent educational coursework, not affiliated with Yandex and not a production robot controller.

## Limitations

This educational implementation uses interval conditions and linear local predictors. The model was evaluated on synthetic data from one city with some repeated feature combinations. Missing predictions use a separate routing fallback and are excluded from MAE, not treated as zero error. Results should not be generalized to other maps or real robots without further experiments.
