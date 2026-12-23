# ECS task execution role
resource "aws_iam_role" "task_execution" {
  name = "${var.project_name}-task-execution-role"

  assume_role_policy = jsonencode({
    "Version" : "2012-10-17",
    "Statement" : [
      {
        "Effect" : "Allow",
        "Principal" : {
          "Service" : "ecs-tasks.amazonaws.com"
        },
        "Action" : "sts:AssumeRole",
        "Condition" : {
          "StringEquals" : {
            "aws:SourceAccount" : var.trust_account_id
          },
          "ArnLike" : {
            "aws:SourceArn" : "arn:aws:ecs:${var.region}:${var.trust_account_id}:*"
          }
        }
      }
    ]
  })

}

resource "aws_iam_role_policy" "read_image_secret" {
  name = "read-db-secret"
  role = aws_iam_role.task_execution.id # links it to the role above

  policy = jsonencode({
    "Version" : "2012-10-17",
    "Statement" : [
      {
        "Sid" : "EcrLogin",
        "Effect" : "Allow",
        "Action" : "ecr:GetAuthorizationToken",
        "Resource" : "*"
      },
      {
        "Sid" : "EcrPull",
        "Effect" : "Allow",
        "Action" : [
          "ecr:BatchCheckLayerAvailability",
          "ecr:GetDownloadUrlForLayer",
          "ecr:BatchGetImage"
        ],
        "Resource" : var.ecr_repository_ARN
      },
      {
        "Sid" : "Logs",
        "Effect" : "Allow",
        "Action" : [
          "logs:CreateLogStream",
          "logs:PutLogEvents"
        ],
        "Resource" : "*"
      },
      {
        "Effect" : "Allow",
        "Action" : "secretsmanager:GetSecretValue",
        "Resource" : var.secret_ARN
      }
    ]
  })
}




# Task Role
resource "aws_iam_role" "task" {
  name = "${var.project_name}-task-role"

  assume_role_policy = jsonencode({
    "Version" : "2012-10-17",
    "Statement" : [
      {
        "Effect" : "Allow",
        "Principal" : {
          "Service" : "ecs-tasks.amazonaws.com"
        },
        "Action" : "sts:AssumeRole",
        "Condition" : {
          "StringEquals" : {
            "aws:SourceAccount" : var.trust_account_id
          },
          "ArnLike" : {
            "aws:SourceArn" : "arn:aws:ecs:${var.region}:${var.trust_account_id}:*"
          }
        }
      }
    ]
  })

}


resource "aws_iam_role_policy" "task-appconfig" {
  name = "read-appconfig"
  role = aws_iam_role.task.id # links it to the task role above

  policy = jsonencode({
    "Version" : "2012-10-17",
    "Statement" : [
      {
        "Effect" : "Allow",
        "Action" : [
          "appconfig:StartConfigurationSession",
          "appconfig:GetLatestConfiguration"
        ],
        "Resource" : "arn:aws:appconfig:${var.resource_region}:${var.resource_account_id}:application/${var.appConfigApplicationId}/environment/${var.appConfigEnvironmentId}/configuration/${var.appConfigProfileId}"
      }
    ]
  })
}