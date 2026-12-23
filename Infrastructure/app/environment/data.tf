data "aws_ecr_repository" "ecr_repo" {
  name = var.project_name
}

data "aws_ecr_image" "latest" {
  repository_name = data.aws_ecr_repository.ecr_repo.name
  most_recent     = true
}
