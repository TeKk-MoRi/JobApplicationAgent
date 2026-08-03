using JobAgent.Domain.Candidates;
using JobAgent.Domain.Jobs;

namespace JobAgent.Infrastructure.Documents;

internal sealed class ApplicationTextBuilder
{
    public IReadOnlyCollection<string> BuildCoverLetterParagraphs(
        JobOpportunity job,
        CandidateProfile profile)
    {
        var matchedSkills = job.MatchScore?.MatchedSkills
            .Take(6)
            .ToArray()
            ?? [];

        var skills = matchedSkills.Length > 0
            ? string.Join(", ", matchedSkills)
            : ".NET, backend architecture, distributed systems, and production API development";

        var domain = job.DomainTags.Count > 0
            ? string.Join(", ", job.DomainTags.Take(3))
            : "business-critical backend systems";

        return
        [
            $"Dear Hiring Team at {job.Company},",
            $"I am applying for the {job.Title} position in {job.Location}. I am a Senior .NET Developer and former Technical Team Lead with {profile.YearsOfExperience}+ years of experience delivering scalable backend systems for logistics, financial, CRM, and e-commerce platforms.",
            "In my most recent work, I led backend delivery and architectural decisions for high-throughput services supporting more than 200,000 daily orders. The systems converted operational data into millions of accounting transactions while maintaining 99.9%+ uptime, and I worked closely with product owners and domain experts to align technical decisions with business priorities.",
            $"This opportunity is particularly relevant to my experience with {skills}. The role's focus on {domain} aligns with my background in building reliable APIs, event-driven services, data-intensive workflows, and maintainable engineering practices.",
            $"I currently reside in {profile.CurrentCountry} and am actively seeking relocation. I would require visa or work-permit sponsorship, and I am prepared to move to {job.Country} as soon as the immigration and relocation process permits.",
            "Thank you for considering my application. I would welcome the opportunity to discuss how my backend engineering, architecture, and technical leadership experience could contribute to your team.",
            "Sincerely,",
            profile.Name
        ];
    }

    public string BuildApplicationAnswers(
        JobOpportunity job,
        CandidateProfile profile)
    {
        var matchedSkills = job.MatchScore?.MatchedSkills
            .Take(10)
            .ToArray()
            ?? [];

        var stack = matchedSkills.Length > 0
            ? string.Join(", ", matchedSkills)
            : "C#, .NET, ASP.NET Core, EF Core, SQL databases, Redis, RabbitMQ, CQRS, and microservices";

        var reason = job.DomainTags.Count > 0
            ? $"The role matches my experience in {string.Join(", ", job.DomainTags.Take(3))} systems and my background with {stack}."
            : $"The role matches my backend engineering and technical leadership experience, particularly my work with {stack}.";

        return $"""
               APPLICATION ANSWERS - {job.Company} - {job.Title}

               Apply URL
               {job.ApplyUrl}

               Do you require visa sponsorship?
               {profile.ApplicationDefaults.VisaSponsorshipAnswer}

               Do you currently have work authorization in {job.Country}?
               {profile.ApplicationDefaults.WorkAuthorizationAnswer}

               Are you willing to relocate?
               {profile.ApplicationDefaults.RelocationAnswer}

               What is your notice period / availability?
               {profile.ApplicationDefaults.NoticePeriodAnswer}

               What are your salary expectations?
               {profile.ApplicationDefaults.SalaryExpectationAnswer}

               Why are you interested in this role?
               {reason}

               What is your relevant technical stack?
               {stack}

               How many years of .NET experience do you have?
               {profile.YearsOfExperience}+ years.

               Sponsorship assessment
               Status: {job.SponsorshipStatus}
               Confidence: {job.SponsorshipConfidenceScore}%
               Evidence: {job.SponsorshipEvidence}

               IMPORTANT
               Review every answer before submitting. The application agent never submits an application.
               """;
    }
}
