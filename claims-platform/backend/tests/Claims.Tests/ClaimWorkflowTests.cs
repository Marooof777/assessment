using Claims.Api.Domain;
using Xunit;

namespace Claims.Tests;

public class ClaimWorkflowTests
{
    static Claim NewClaim() => new() { ClaimantId = "c1", AmountClaimed = 1000m };

    [Fact]
    public void Assigning_a_submitted_claim_moves_it_to_review()
    {
        var c = NewClaim();
        ClaimWorkflow.Assign(c, "o1");
        Assert.Equal(ClaimStatus.UnderReview, c.Status);
        Assert.Equal("o1", c.AssignedOfficerId);
    }

    [Fact]
    public void Only_assigned_officer_can_decide()
    {
        var c = NewClaim();
        ClaimWorkflow.Assign(c, "o1");
        Assert.Throws<DomainException>(() => ClaimWorkflow.Approve(c, "o2", 500m, null));
    }

    [Fact]
    public void Cannot_approve_more_than_claimed()
    {
        var c = NewClaim();
        ClaimWorkflow.Assign(c, "o1");
        Assert.Throws<DomainException>(() => ClaimWorkflow.Approve(c, "o1", 1500m, null));
    }

    [Fact]
    public void Info_request_round_trip_returns_claim_to_review()
    {
        var c = NewClaim();
        ClaimWorkflow.Assign(c, "o1");
        ClaimWorkflow.RequestInfo(c, "o1", "Send photos");
        Assert.Equal(ClaimStatus.InfoRequested, c.Status);
        ClaimWorkflow.ProvideInfo(c, "c1", "Attached");
        Assert.Equal(ClaimStatus.UnderReview, c.Status);
        Assert.NotNull(c.InfoRequests.Single().AnsweredAt);
    }

    [Fact]
    public void Another_claimant_cannot_answer()
    {
        var c = NewClaim();
        ClaimWorkflow.Assign(c, "o1");
        ClaimWorkflow.RequestInfo(c, "o1", "Send photos");
        Assert.Throws<DomainException>(() => ClaimWorkflow.ProvideInfo(c, "c2", "x"));
    }

    [Fact]
    public void Cannot_settle_before_approval()
    {
        var c = NewClaim();
        ClaimWorkflow.Assign(c, "o1");
        Assert.Throws<DomainException>(() => ClaimWorkflow.Settle(c, "o1"));
    }

    [Fact]
    public void Rejection_requires_reason_and_closes_claim()
    {
        var c = NewClaim();
        ClaimWorkflow.Assign(c, "o1");
        Assert.Throws<DomainException>(() => ClaimWorkflow.Reject(c, "o1", " "));
        ClaimWorkflow.Reject(c, "o1", "Not covered");
        Assert.False(c.IsOpen);
        Assert.Equal(0m, c.OutstandingExposure);
    }

    [Fact]
    public void Exposure_uses_reserve_when_set_and_settlement_clears_it()
    {
        var c = NewClaim();
        Assert.Equal(1000m, c.OutstandingExposure);
        ClaimWorkflow.Assign(c, "o1");
        ClaimWorkflow.SetReserve(c, "o1", 700m);
        Assert.Equal(700m, c.OutstandingExposure);
        ClaimWorkflow.Approve(c, "o1", 650m, "ok");
        ClaimWorkflow.Settle(c, "o1");
        Assert.Equal(650m, c.SettledAmount);
        Assert.Equal(0m, c.OutstandingExposure);
    }
}
