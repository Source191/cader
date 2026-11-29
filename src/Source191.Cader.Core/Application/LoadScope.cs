namespace Source191.Cader.Application;

/// <summary>
/// What a tab's load is asked to read: what may have changed (the console opening, a show, the timer, a heard change) or
/// everything (F5, and the reload after an action, whose own changes no watch may have reported yet). Only the worktrees
/// scan reads less for what changed; the other loads read the same either way.
/// </summary>
public enum LoadScope
{
    WhatChanged,
    Everything,
}