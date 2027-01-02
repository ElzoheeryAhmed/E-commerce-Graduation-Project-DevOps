resource "aws_ecr_repository" "ecommerce_repo" {
  name                 = var.project_name
  image_tag_mutability = "IMMUTABLE_WITH_EXCLUSION"
  force_delete         = true

  image_tag_mutability_exclusion_filter {
    filter      = "latest*"
    filter_type = "WILDCARD"
  }

  // Enable image scanning on push
  //It is a basic scan, scans every pushed image for known vulnerabilities
  image_scanning_configuration {
    scan_on_push = true
  }

  encryption_configuration {
    encryption_type = "AES256"
  }

}


resource "aws_ecr_lifecycle_policy" "ecommerce_repo_lifecycle" {
  repository = aws_ecr_repository.ecommerce_repo.name

  policy = jsonencode({
    rules = [{
      rulePriority = 1
      description  = "Keep the newest 30 images, whatever their tags"
      selection = {
        tagStatus   = "any"
        countType   = "imageCountMoreThan"
        countNumber = 30
      }
      action = { type = "expire" }
    }]
  })
}



####################GITHUB#########################

resource "github_actions_variable" "repo_vars" {
  for_each      = local.github_repo_vars
  repository    = var.github_repo
  variable_name = each.key
  value         = each.value
}

resource "github_actions_secret" "ecr_push_role" {
  repository  = var.github_repo
  secret_name = "AWS_ECR_PUSHROLE_ARN"
  value       = aws_iam_role.github_ecr_push.arn
}


################ GITHUB ECR Image pushing ########################

resource "aws_iam_openid_connect_provider" "github" {
  url            = "https://token.actions.githubusercontent.com"
  client_id_list = ["sts.amazonaws.com"]
}


resource "aws_iam_role" "github_ecr_push" {
  name = "${var.project_name}-github-ecr_role"

  assume_role_policy = jsonencode({
    Version = "2012-10-17"
    Statement = [{
      Effect    = "Allow"
      Principal = { Federated = aws_iam_openid_connect_provider.github.arn }
      Action    = "sts:AssumeRoleWithWebIdentity"
      Condition = {
        StringEquals = {
          "token.actions.githubusercontent.com:aud" = "sts.amazonaws.com"
        "token.actions.githubusercontent.com:sub" = "repo:${var.github_owner}@${var.github_owner_id}/${var.github_repo}@${var.github_repo_id}:ref:refs/heads/main" }
      }
    }]
  })
}



resource "aws_iam_role_policy" "github_ecr_push" {
  name = "ecr-push"
  role = aws_iam_role.github_ecr_push.id

  policy = jsonencode({
    Version = "2012-10-17"
    Statement = [
      {
        Effect   = "Allow"
        Action   = "ecr:GetAuthorizationToken"
        Resource = "*"
      },
      {
        Effect = "Allow"
        Action = [
          "ecr:BatchCheckLayerAvailability",
          "ecr:BatchGetImage",
          "ecr:InitiateLayerUpload",
          "ecr:UploadLayerPart",
          "ecr:CompleteLayerUpload",
          "ecr:PutImage"
        ]
        Resource = aws_ecr_repository.ecommerce_repo.arn
      },

    ]
  })
}



