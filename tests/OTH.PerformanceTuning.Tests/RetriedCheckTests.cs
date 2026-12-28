using System;
using System.Collections.Generic;
using OTH.PerformanceTuning.Core;
using Xunit;

namespace OTH.PerformanceTuning.Tests;

public class RetriedCheckTests
{
    private readonly List<bool> runs = [];
    private readonly List<string> warnings = [];
    private readonly RetriedCheck check;
    private bool failing;

    public RetriedCheckTests()
    {
        check = new RetriedCheck("Grass", Work, warnings.Add);
    }

    [Fact]
    public void TellsTheWorkThatTheRunBeforeFailed()
    {
        failing = true;
        check.Run();
        failing = false;
        check.Run();
        check.Run();

        Assert.Equal([false, true, false], runs);
        Assert.Contains("tried again", Assert.Single(warnings));
    }

    [Fact]
    public void GivesUpAfterSeveralFailuresInARow()
    {
        failing = true;
        for (int run = 0; run < RetriedCheck.FailuresAllowed + 3; run++)
        {
            check.Run();
        }

        Assert.Equal(RetriedCheck.FailuresAllowed, runs.Count);
        Assert.Contains("given up", warnings[^1]);
    }

    [Fact]
    public void CountsOnlyTheFailuresInARow()
    {
        for (int run = 0; run < 2 * RetriedCheck.FailuresAllowed; run++)
        {
            failing = run % 2 == 0;
            check.Run();
        }

        Assert.Equal(2 * RetriedCheck.FailuresAllowed, runs.Count);
    }

    private void Work(bool again)
    {
        runs.Add(again);
        if (failing)
        {
            throw new InvalidOperationException("no map");
        }
    }
}
