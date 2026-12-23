# Dialectic Arena

**Where ideas challenge ideas.**

Dialectic Arena is an experimental multi-agent interaction platform that explores how independent AI models can reason, challenge assumptions, exchange perspectives, and develop ideas through conversation.

It runs locally using Ollama, allowing different models to interact without relying on hosted language-model APIs.

The goal is not simply to make models debate. It is to explore how meaningful interaction emerges when different reasoning styles are allowed to engage with one another.

## Current Features

- **Local model execution:** Uses Ollama to run language models locally.
- **Multiple participants:** Two independently configured AI participants with distinct personalities and reasoning styles.
- **Adversarial Debate:** A structured interaction mode where participants challenge arguments, examine assumptions, and defend positions.
- **Emergent Interaction:** An open-ended mode where participants can agree, disagree, collaborate, reconsider their positions, or explore unexpected directions.
- **Streaming responses:** Interaction output is delivered progressively to the frontend.
- **Conversation context:** Each participant receives the preceding discussion as context.
- **Automated tests:** Unit tests verify turn selection, model selection, interaction instructions, and transcript handling.

## Technology Stack

| Component | Technology |
|---|---|
| Backend | ASP.NET Core / C# |
| Frontend | HTML, CSS, JavaScript |
| Model runtime | Ollama |
| Models | Qwen 3 8B, Gemma 3 4B |
| API communication | HTTP |
| Response delivery | Server-Sent Events |
| Testing | xUnit |

## Architecture

The application is intentionally kept relatively small and modular.

```text
Dialectic Arena
│
├── Frontend
│   ├── index.html
│   ├── style.css
│   └── app.js
│
├── API
│   └── InteractionEndpoints
│
├── Interaction
│   ├── InteractionCoordinator
│   └── InteractionMode
│
├── Agents
│   ├── AgentProfile
│   └── AgentDefinitions
│
├── Infrastructure
│   ├── IModelClient
│   └── OllamaClient
│
└── Models
    └── InteractionModels
```

### Architectural responsibilities

- **API:** Exposes the interaction endpoints and handles client communication.
- **Interaction Coordinator:** Manages participant selection, conversation history, and interaction instructions.
- **Agent Definitions:** Defines the participants, their personalities, and their assigned models.
- **Model Client:** Abstracts communication with the underlying language-model runtime.
- **Frontend:** Provides the interface for starting and observing interactions.

The coordinator currently manages turn-taking deterministically. Autonomous turn selection and stopping decisions are potential future experiments.

## Interaction Modes

### Adversarial Debate

A structured disagreement-oriented interaction.

Participants are instructed to:

- Examine the opposing participant's reasoning.
- Identify weaknesses and unsupported assumptions.
- Defend their positions.
- Acknowledge valid counterarguments.
- Prioritize reasoning over winning.

### Emergent Interaction

An open-ended conversation without a predetermined requirement to agree, disagree, persuade, or reach a conclusion.

Participants are encouraged to:

- Respond to the substance of previous contributions.
- Think independently and reconsider earlier positions.
- Introduce genuinely different perspectives.
- Avoid repetitive or circular exchanges.
- Explore concrete examples and consequences where relevant.

The purpose is to experiment with interaction that is less constrained by conventional debate structures.

## Getting Started

### Prerequisites

- .NET 10 SDK
- Ollama
- The language models used by the application

Install the models:

```bash
ollama pull qwen3:8b
ollama pull gemma3:4b
```

Start Ollama if it is not already running:

```bash
ollama serve
```

### Run the application

From the project directory:

```bash
cd ~/DialecticArena
dotnet run
```

Open the application at:

http://localhost:5158

### Run tests

```bash
dotnet test Tests/DialecticArena.Tests
```

## Project Status

Dialectic Arena is an active experiment.

The current implementation establishes the basic interaction architecture and supports two different conversation modes using local models.

The next development milestone is external research integration.

The intention is to allow participants to work from a shared collection of external evidence before and during their conversations, while keeping language-model inference local.

## Planned Experiments

- External research integration using Tavily.
- Shared evidence and source references for both participants.
- Better handling of unsupported factual claims.
- More adaptive interaction and turn-taking.
- Participant-initiated research during conversations.
- Comparing structured debate with emergent interaction.

These are planned capabilities, not features currently implemented.

## Design Philosophy

Dialectic Arena is an experiment in interaction, not a claim that language models possess consciousness, emotions, or human-like understanding.

The focus is on observing how different models respond to one another, how their reasoning changes during an exchange, and what makes their conversations more substantive and useful.

**The interesting part isn't what one model can say. It's what happens when different perspectives interact.**
