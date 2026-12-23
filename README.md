# Dialectic Arena

### Where ideas challenge ideas.

Dialectic Arena is an experimental multi-agent interaction platform that explores what happens when independently configured AI models engage in structured conversations.

Rather than treating AI as a single question-and-answer system, Dialectic Arena places two AI participants in a shared conversation. Each participant can use a different model, provider, and conversational role.

The goal is to explore how different models reason, challenge assumptions, exchange perspectives, and develop ideas through interaction.

The project supports both local model execution and cloud-based model providers, allowing experiments with different combinations of models.

---

## Core Features

- **Multiple AI participants** — Configure an Analyst and a Challenger independently.
- **Multiple model providers** — Use local models through Ollama or cloud models through OpenRouter.
- **Independent model selection** — Choose a provider and model separately for each participant.
- **Adversarial Debate** — Participants challenge arguments, examine assumptions, identify weaknesses, and defend their reasoning.
- **Emergent Interaction** — Participants engage in open-ended conversations without being required to agree, disagree, or reach a conclusion.
- **Streaming responses** — Responses appear progressively as models generate their output.
- **Conversation context** — Participants receive the preceding discussion as context for their contributions.
- **Automated evaluation** — Evaluate completed interactions against defined criteria.
- **PDF export** — Export completed conversations for later review.
- **Automated tests** — Verify interaction coordination, model selection, turn handling, and prompt construction.

---

## Technology Stack

| Component | Technology |
|---|---|
| Backend | ASP.NET Core / C# |
| Frontend | HTML, CSS, JavaScript |
| Runtime | .NET 10 |
| Local model provider | Ollama |
| Cloud model provider | OpenRouter |
| Local models | Qwen 3 8B, Gemma 3 4B |
| Cloud models | GPT-OSS 120B, DeepSeek Flash |
| Communication | HTTP |
| Streaming | Server-Sent Events (SSE) |
| Testing | xUnit |

The application uses a provider abstraction so that interaction logic does not need to know the implementation details of individual model providers.

---

## Project Structure

```text
DialecticArena/
│
├── Agents/
│   ├── AgentDefinitions.cs
│   └── AgentProfile.cs
│
├── Api/
│   ├── InteractionEndpoints.cs
│   └── ModelEndpoints.cs
│
├── Evaluation/
│   ├── DialecticEvaluator.cs
│   ├── EvaluationCriteria.cs
│   ├── EvaluationJsonSchema.cs
│   ├── EvaluationModels.cs
│   └── OllamaChatClientAdapter.cs
│
├── Infrastructure/
│   ├── IModelClient.cs
│   ├── ModelClientResolver.cs
│   ├── OllamaClient.cs
│   └── OpenRouterClient.cs
│
├── Interaction/
│   ├── InteractionCoordinator.cs
│   └── InteractionMode.cs
│
├── Models/
│   ├── InteractionModels.cs
│   └── ModelSelection.cs
│
├── Tools/
│   └── EvaluatorSmokeTest/
│       ├── EvaluatorSmokeTest.csproj
│       └── Program.cs
│
├── Tests/
│   └── DialecticArena.Tests/
│       ├── DialecticArena.Tests.csproj
│       └── InteractionCoordinatorTests.cs
│
├── wwwroot/
│   ├── app.js
│   ├── index.html
│   └── style.css
│
├── Program.cs
├── DialecticArena.csproj
├── appsettings.json
├── appsettings.Development.json
├── .gitignore
└── README.md
```

### Architectural Responsibilities

**Agents**

Define the participant profiles and their conversational characteristics.

**API**

Exposes endpoints for model discovery, debate execution, streaming interactions, and evaluation.

**Evaluation**

Contains the evaluation engine, evaluation criteria, structured output schema, and evaluation models. The Ollama adapter provides the evaluator with access to a local model independently of the participant model-provider configuration.

**Infrastructure**

Provides the model-provider abstraction and implementations.

- `IModelClient` defines the common model interaction interface.
- `ModelClientResolver` selects the appropriate provider implementation.
- `OllamaClient` communicates with locally hosted models.
- `OpenRouterClient` communicates with cloud-hosted models.

**Interaction**

Contains the interaction coordinator and interaction modes. The coordinator manages turn-taking, participant selection, conversation history, prompt construction, and model selection.

**Models**

Contains the application's interaction and model-selection data structures.

**Tools**

Contains standalone utilities for development and experimentation, including the evaluator smoke-test application.

**Tests**

Contains automated tests for application behavior, including interaction coordination.

**wwwroot**

Contains the browser-based user interface and its client-side logic.

---

## Model Configuration

Each participant can independently select a provider and model.

### Local — Ollama

- Qwen 3 8B (`qwen3:8b`)
- Gemma 3 4B (`gemma3:4b`)

### Cloud — OpenRouter

- GPT-OSS 120B (`openai/gpt-oss-120b`)
- DeepSeek Flash (`deepseek/deepseek-v4.1-flash-1214`)

This allows experiments with different combinations of local and cloud models, including conversations where both participants use different providers.

Cloud API credentials are configured on the backend and are not exposed to the frontend.

---

## Interaction Modes

### 1. Adversarial Debate

Participants are instructed to critically examine each other's contributions.

The interaction emphasizes:

- Challenging assumptions and reasoning.
- Identifying logical weaknesses.
- Defending positions with arguments.
- Acknowledging valid counterarguments.
- Prioritizing substantive reasoning over simply winning an argument.

The objective is not necessarily to reach agreement, but to test ideas through opposing perspectives.

### 2. Emergent Interaction

Participants engage in open-ended conversations without being forced into opposing positions.

They are encouraged to:

- Respond to the substance of previous contributions.
- Develop independent perspectives.
- Reconsider or refine earlier ideas.
- Introduce new insights and connections.
- Avoid repetitive or circular exchanges.

The objective is to observe what kinds of conversations emerge when participants are given room to explore an idea.

---

## Getting Started

### Prerequisites

- .NET 10 SDK
- Ollama (for local model execution)

Cloud model execution additionally requires an OpenRouter account and API key.

### 1. Clone the repository

```bash
git clone https://github.com/phantomlogic4arjun/DialecticArena.git
cd DialecticArena
```

### 2. Prepare local models

Install Ollama and download the models:

```bash
ollama pull qwen3:8b
ollama pull gemma3:4b
```

Start Ollama:

```bash
ollama serve
```

### 3. Configure cloud access (optional)

Configure your OpenRouter API key using .NET User Secrets rather than placing it in source-controlled configuration files.

For example:

```bash
dotnet user-secrets init
dotnet user-secrets set "OpenRouter:ApiKey" "YOUR_API_KEY"
```

The configuration key should match the application's OpenRouter settings.

### 4. Run the application

From the project directory:

```bash
dotnet run
```

Open the application in your browser:

```text
http://localhost:5158
```

### 5. Run automated tests

```bash
dotnet test Tests/DialecticArena.Tests
```

---

## Current Project Status

Dialectic Arena currently supports:

- Two independently configurable AI participants.
- Local and cloud model providers.
- Independent provider and model selection.
- Adversarial and emergent interaction modes.
- Progressive response streaming.
- Conversation context across turns.
- Automated interaction evaluation.
- PDF conversation export.
- Automated interaction tests.

The current architecture separates interaction coordination, model-provider communication, and evaluation to make future experimentation easier.

---

## Future Experiments

The next direction is to explore how external information and more adaptive interactions can improve conversations.

Potential experiments include:

- **External research integration** — Introduce tools such as Tavily to retrieve relevant information during conversations.
- **Shared evidence and references** — Allow participants to use retrieved sources and distinguish sourced information from unsupported claims.
- **Participant-initiated research** — Explore whether participants can recognize when additional information is needed and request it.
- **Adaptive interaction** — Experiment with more flexible turn-taking and interaction strategies.
- **Interaction analysis** — Compare the quality and development of conversations across different model combinations and interaction modes.

These are planned experiments, not currently implemented features.

---

## Design Philosophy

Dialectic Arena does not attempt to establish that AI models possess consciousness, emotions, or human-like understanding.

Instead, it focuses on observable behavior: how models respond to different perspectives, how their arguments develop, how they handle disagreement, and whether interactions produce useful insights.

The intention is to build an environment for experimentation rather than simply another chatbot interface.

---

**The interesting part isn't what one model can say. It's what happens when different perspectives interact.**