using System.Text.Json;

namespace DialecticArena.Evaluation;

public static class EvaluationJsonSchema
{
    public static JsonElement Schema { get; } =
        JsonDocument.Parse(
            """
            {
              "type": "object",
              "properties": {
                "EvaluatedAt": {
                  "type": "string"
                },
                "Participants": {
                  "type": "array",
                  "minItems": 2,
                  "maxItems": 2,
                  "items": {
                    "type": "object",
                    "properties": {
                      "Participant": {
                        "type": "string"
                      },
                      "Assessments": {
                        "type": "array",
                        "minItems": 6,
                        "maxItems": 6,
                        "items": {
                          "$ref": "#/$defs/criterionAssessment"
                        }
                      },
                      "Strengths": {
                        "type": "array",
                        "items": {
                          "type": "string"
                        }
                      },
                      "ImprovementAreas": {
                        "type": "array",
                        "items": {
                          "type": "string"
                        }
                      }
                    },
                    "required": [
                      "Participant",
                      "Assessments",
                      "Strengths",
                      "ImprovementAreas"
                    ],
                    "additionalProperties": false
                  }
                },
                "Interaction": {
                  "type": "object",
                  "properties": {
                    "Assessments": {
                      "type": "array",
                      "minItems": 3,
                      "maxItems": 3,
                      "items": {
                        "$ref": "#/$defs/criterionAssessment"
                      }
                    },
                    "RepeatedPatterns": {
                      "type": "array",
                      "items": {
                        "type": "string"
                      }
                    },
                    "UnsupportedClaims": {
                      "type": "array",
                      "items": {
                        "type": "string"
                      }
                    },
                    "Summary": {
                      "type": "string"
                    }
                  },
                  "required": [
                    "Assessments",
                    "RepeatedPatterns",
                    "UnsupportedClaims",
                    "Summary"
                  ],
                  "additionalProperties": false
                }
              },
              "required": [
                "EvaluatedAt",
                "Participants",
                "Interaction"
              ],
              "additionalProperties": false,
              "$defs": {
                "criterionAssessment": {
                  "type": "object",
                  "properties": {
                    "CriterionId": {
                      "type": "string"
                    },
                    "Score": {
                      "type": "integer",
                      "minimum": 1,
                      "maximum": 5
                    },
                    "Explanation": {
                      "type": "string"
                    },
                    "TranscriptEvidence": {
                      "type": "array",
                      "items": {
                        "type": "string"
                      }
                    }
                  },
                  "required": [
                    "CriterionId",
                    "Score",
                    "Explanation",
                    "TranscriptEvidence"
                  ],
                  "additionalProperties": false
                }
              }
            }
            """
        ).RootElement.Clone();
}