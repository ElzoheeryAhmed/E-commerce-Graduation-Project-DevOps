# ECS task execution role
resource "aws_iam_role" "task_execution" {
  name = "${local.iam_prefix}-task-execution-role"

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
  name = "${local.iam_prefix}-read-db-secret-policy"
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
        "Resource" : "arn:aws:logs:${var.region}:${var.resource_account_id}:log-group:/ecs/${var.prefix}:*"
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
  name = "${local.iam_prefix}-task-role"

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
  name = "${local.iam_prefix}-read-appconfig-policy"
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



#############################

data "aws_iam_openid_connect_provider" "github" {
  url = "https://token.actions.githubusercontent.com"
}

resource "aws_iam_role" "github_deploy" {
  name = "${local.iam_prefix}-github-role"

  assume_role_policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Effect    = "Allow"
      Principal = { Federated = data.aws_iam_openid_connect_provider.github.arn }
      Action    = "sts:AssumeRoleWithWebIdentity"
      Condition = {
        StringEquals = {
          "token.actions.githubusercontent.com:aud" = "sts.amazonaws.com"
"token.actions.githubusercontent.com:sub" = "repo:${var.github_owner}@${var.github_owner_id}/${var.github_repo}@${var.github_repo_id}:environment:${var.environment}"        }
      }
    }]
  })
}


resource "aws_iam_role_policy" "github_deploy" {
  name = "${local.iam_prefix}-ecs-deploy-policy"
  role = aws_iam_role.github_deploy.id

  policy = jsonencode({
    Version = "2012-10-17"
    Statement = [
      {
        Effect   = "Allow"
        Action   = ["ecs:DescribeTaskDefinition", "ecs:RegisterTaskDefinition"]
        Resource = "*"
      },
      {
        Effect   = "Allow"
        Action   = ["ecs:DescribeServices", "ecs:UpdateService"]
        Resource = "arn:aws:ecs:${var.region}:${var.resource_account_id}:service/${var.prefix}-cluster/${var.prefix}-service"
      },
      {
        Effect   = "Allow"
        Action   = "iam:PassRole"
        Resource = [aws_iam_role.task_execution.arn, aws_iam_role.task.arn]
        Condition = {
          StringEquals = { "iam:PassedToService" = "ecs-tasks.amazonaws.com" }
        }
      },
      {
      Effect = "Allow"
      Action = [
        "elasticloadbalancing:DescribeTargetGroups",
        "elasticloadbalancing:DescribeLoadBalancers"
      ]
      Resource = "*"
    }
    ]
  })
}


